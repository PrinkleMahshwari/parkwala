using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using ParkWala.API.Data;
using ParkWala.API.Models;

namespace ParkWala.API.Services
{
    public interface INotificationService
    {
        Task<Notification> CreateAsync(int userId, string title, string message, string type = "System");
        Task<List<Notification>> GetForUserAsync(int userId, bool unreadOnly = false);
        Task<bool> MarkAsReadAsync(int notificationId, int userId);
        Task<int> MarkAllAsReadAsync(int userId);
    }

    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext _db;

        public NotificationService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<Notification> CreateAsync(int userId, string title, string message, string type = "System")
        {
            var note = new Notification
            {
                UserId = userId,
                Title = title.Trim(),
                Message = message.Trim(),
                Type = type.Trim(),
                IsRead = false
            };

            _db.Notifications.Add(note);
            await _db.SaveChangesAsync();
            return note;
        }

        public Task<List<Notification>> GetForUserAsync(int userId, bool unreadOnly = false)
        {
            var query = _db.Notifications
                .AsNoTracking()
                .Where(n => !n.IsDeleted && n.UserId == userId);

            if (unreadOnly)
                query = query.Where(n => !n.IsRead);

            return query.OrderByDescending(n => n.CreatedAt).ToListAsync();
        }

        public async Task<bool> MarkAsReadAsync(int notificationId, int userId)
        {
            var note = await _db.Notifications
                .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId && !n.IsDeleted);
            if (note == null) return false;

            note.MarkAsRead();
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<int> MarkAllAsReadAsync(int userId)
        {
            var notes = await _db.Notifications
                .Where(n => n.UserId == userId && !n.IsDeleted && !n.IsRead)
                .ToListAsync();

            foreach (var n in notes)
                n.MarkAsRead();

            await _db.SaveChangesAsync();
            return notes.Count;
        }
    }

    public interface IActivityLogService
    {
        Task LogAsync(
            int? userId,
            string action,
            string? entityName = null,
            int? entityId = null,
            string? details = null,
            string? ipAddress = null);

        Task<List<ActivityLog>> GetRecentAsync(int take = 100);
    }

    public class ActivityLogService : IActivityLogService
    {
        private readonly ApplicationDbContext _db;

        public ActivityLogService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task LogAsync(
            int? userId,
            string action,
            string? entityName = null,
            int? entityId = null,
            string? details = null,
            string? ipAddress = null)
        {
            _db.ActivityLogs.Add(new ActivityLog
            {
                UserId = userId,
                Action = action,
                EntityName = entityName,
                EntityId = entityId,
                Details = details,
                IpAddress = ipAddress
            });
            await _db.SaveChangesAsync();
        }

        public Task<List<ActivityLog>> GetRecentAsync(int take = 100)
        {
            var limit = Math.Clamp(take, 1, 500);
            return _db.ActivityLogs
                .AsNoTracking()
                .Include(l => l.User)
                .OrderByDescending(l => l.Timestamp)
                .Take(limit)
                .ToListAsync();
        }
    }

    // Brevo Free HTTPS REST Email Wrapper (300/day free, works where SMTP ports are blocked)
    public interface IEmailService
    {
        Task<bool> SendEmailAsync(string toEmail, string toName, string subject, string htmlBody);
    }

    public class BrevoEmailService : IEmailService
    {
        private readonly IHttpClientFactory _httpFactory;
        private readonly IConfiguration _config;
        private readonly ILogger<BrevoEmailService> _logger;

        public BrevoEmailService(
            IHttpClientFactory httpFactory,
            IConfiguration config,
            ILogger<BrevoEmailService> logger)
        {
            _httpFactory = httpFactory;
            _config = config;
            _logger = logger;
        }

        public async Task<bool> SendEmailAsync(string toEmail, string toName, string subject, string htmlBody)
        {
            var apiKey = _config["Brevo:ApiKey"];
            var configuredSender = _config["Brevo:SenderEmail"];
            var configuredName = _config["Brevo:SenderName"];

            var senderEmail = string.IsNullOrWhiteSpace(configuredSender)
                ? "noreply@parkwala.pk"
                : configuredSender.Trim();
            var senderName = string.IsNullOrWhiteSpace(configuredName)
                ? "ParkWala"
                : configuredName.Trim();

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogInformation(
                    "Brevo:ApiKey not configured. Skipped email '{Subject}' to {Email}.",
                    subject, toEmail);
                return false;
            }

            var payload = new Dictionary<string, object>
            {
                ["sender"] = new { name = senderName, email = senderEmail },
                ["to"] = new[] { new { email = toEmail.Trim(), name = toName.Trim() } },
                ["subject"] = subject,
                ["htmlContent"] = htmlBody
            };

            // Sandbox drop mode (set Brevo__Sandbox=true in .env during local dev)
            if (bool.TryParse(_config["Brevo:Sandbox"], out var isSandbox) && isSandbox)
            {
                payload["headers"] = new Dictionary<string, string>
                {
                    ["X-Sib-Sandbox"] = "drop"
                };
            }

            var client = _httpFactory.CreateClient("Brevo");
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
            req.Headers.Add("api-key", apiKey.Trim());
            req.Content = JsonContent.Create(payload);

            try
            {
                var res = await client.SendAsync(req);
                if (!res.IsSuccessStatusCode)
                {
                    var body = await res.Content.ReadAsStringAsync();
                    _logger.LogWarning("Brevo email failed ({Status}): {Body}", res.StatusCode, body);
                    return false;
                }

                return true;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogWarning(ex, "Brevo request failed or timed out for '{Subject}' to {Email}.", subject, toEmail);
                return false;
            }
        }
    }
}