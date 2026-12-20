using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParkWala.API.Data;
using ParkWala.API.DTOs;
using ParkWala.API.Helpers;
using ParkWala.API.Models;
using ParkWala.API.Services;

namespace ParkWala.API.Controllers
{
    public class FeatureFeedbackDto
    {
        public bool IsApproved { get; set; } = true;
        public bool IsFeatured { get; set; }
        public int DisplayOrder { get; set; } = 0;
    }

    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly ApplicationDbContext _db;
        private readonly IEmailService _email;
        private readonly IAuthService _authService;
        private readonly IConfiguration _config;

        public AdminController(
            ApplicationDbContext db,
            IEmailService email,
            IAuthService authService,
            IConfiguration config)
        {
            _db = db;
            _email = email;
            _authService = authService;
            _config = config;
        }

        // Brevo HTTPS REST API Email Test (optional query param falls back to official email)
        [HttpPost("test-email")]
        public async Task<IActionResult> TestEmail([FromQuery, EmailAddress] string? toEmail = null)
        {
            var fallbackEmail = _config["Brevo:SenderEmail"] ?? "parkwala.official@gmail.com";
            var cleanEmail = (string.IsNullOrWhiteSpace(toEmail) ? fallbackEmail : toEmail).Trim().ToLowerInvariant();
            var isSandbox = bool.TryParse(_config["Brevo:Sandbox"], out var sb) && sb;

            var sent = await _email.SendEmailAsync(
                cleanEmail,
                "ParkWala Admin",
                "ParkWala Brevo Test Email",
                $"<p>Brevo transactional email integration is working.</p><p>UTC Time: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC</p><p>Sandbox Mode: {isSandbox}</p>");

            return Ok(new
            {
                sent,
                sandbox = isSandbox,
                toEmail = cleanEmail,
                message = sent
                    ? (isSandbox
                        ? "Brevo accepted the request in Sandbox drop mode (no real email delivered)."
                        : "Brevo accepted the email for real delivery. Check Inbox and Spam/Promotions.")
                    : "Brevo failed or is not configured. Check logs for details."
            });
        }

        // KPI endpoint matching frontend AdminKpiGrid contract
        [HttpGet("kpis")]
        public async Task<IActionResult> GetKpis()
        {
            var totalUsers = await _db.Users.CountAsync(u => !u.IsDeleted && u.Role != UserRole.Admin);
            var totalOwners = await _db.Owners.CountAsync(o => !o.IsDeleted);
            var verifiedOwners = await _db.Owners.CountAsync(o => !o.IsDeleted && o.VerificationStatus == VerificationStatus.Approved);
            var activeCustomers = await _db.Customers.CountAsync(c => !c.IsDeleted);
            var totalSpaces = await _db.ParkingSpaces.CountAsync(s => !s.IsDeleted);
            var approvedSpaces = await _db.ParkingSpaces.CountAsync(s => !s.IsDeleted && s.VerificationStatus == VerificationStatus.Approved);
            var totalBookings = await _db.Bookings.CountAsync(b => !b.IsDeleted);
            var pendingVerifications = await _db.VerificationRequests.CountAsync(v => !v.IsDeleted && v.Status == VerificationStatus.Pending);
            var pendingWithdrawals = await _db.Transactions.CountAsync(t => !t.IsDeleted && t.Type == TransactionType.WithdrawalRequest && t.Status == TransactionStatus.Pending);
            var openQueries = await _db.Queries.CountAsync(q => !q.IsDeleted && (q.Status == QueryStatus.Open || q.Status == QueryStatus.InProgress));

            var paidPayments = _db.Payments.Where(p => !p.IsDeleted && p.Status == PaymentStatus.Paid);
            var grossBookingVolume = await paidPayments.SumAsync(p => (decimal?)p.Amount) ?? 0m;
            var platformCommissionRevenue = await paidPayments.SumAsync(p => (decimal?)p.PlatformFee) ?? 0m;
            var totalOwnerPayoutShare = await paidPayments.SumAsync(p => (decimal?)p.OwnerNetAmount) ?? 0m;

            var avgBookings = totalUsers > 0
                ? Math.Round((decimal)totalBookings / totalUsers, 1)
                : totalBookings;

            return Ok(new
            {
                commissionRatePercent = 15,
                totalUsers,
                activeCustomers,
                totalCustomers = activeCustomers,
                totalOwners,
                verifiedOwners,
                totalSpaces,
                approvedSpaces,
                totalBookings,
                avgBookings,
                pendingVerifications,
                pendingWithdrawals,
                openQueries,
                grossBookingVolume,
                totalRevenue = grossBookingVolume,
                platformCommissionRevenue,
                totalOwnerPayoutShare
            });
        }

        // Platform KPIs & 15% Commission Revenue Summary
        [HttpGet("dashboard")]
        public Task<IActionResult> GetDashboard() => GetKpis();

        // List all Owners & Customers (and Admin when explicitly filtered) with search/filter/sort
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers(
            [FromQuery] string? role = null,
            [FromQuery] string? status = null,
            [FromQuery] string? search = null,
            [FromQuery] string sortDir = "desc")
        {
            var query = _db.Users
                .AsNoTracking()
                .Where(u => !u.IsDeleted);

            if (!string.IsNullOrWhiteSpace(role) && Enum.TryParse<UserRole>(role, true, out var parsedRole))
                query = query.Where(u => u.Role == parsedRole);
            else
                query = query.Where(u => u.Role != UserRole.Admin);

            if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<AccountStatus>(status, true, out var parsedStatus))
                query = query.Where(u => u.AccountStatus == parsedStatus);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(u =>
                    (u.FullName != null && EF.Functions.Like(u.FullName, $"%{term}%")) ||
                    (u.Email != null && EF.Functions.Like(u.Email, $"%{term}%")) ||
                    (u.PhoneNumber != null && EF.Functions.Like(u.PhoneNumber, $"%{term}%")) ||
                    u.OwnerProfiles.Any(o => !o.IsDeleted &&
                        ((o.BusinessName != null && EF.Functions.Like(o.BusinessName, $"%{term}%")) ||
                         (o.CnicNumber != null && EF.Functions.Like(o.CnicNumber, $"%{term}%")))));
            }

            query = sortDir.Equals("asc", StringComparison.OrdinalIgnoreCase)
                ? query.OrderBy(u => u.CreatedAt)
                : query.OrderByDescending(u => u.CreatedAt);

            var users = await query
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.Email,
                    Role = u.Role.ToString(),
                    u.PhoneNumber,
                    AccountStatus = u.AccountStatus.ToString(),
                    u.WarningCount,
                    u.BlockedUntil,
                    u.CreatedAt,
                    OwnerVerification = u.OwnerProfiles
                        .Where(o => !o.IsDeleted)
                        .Select(o => o.VerificationStatus.ToString())
                        .FirstOrDefault(),
                    OwnerProfile = u.OwnerProfiles
                        .Where(o => !o.IsDeleted)
                        .Select(o => new
                        {
                            o.Id,
                            o.BusinessName,
                            o.CnicNumber,
                            VerificationStatus = o.VerificationStatus.ToString(),
                            o.WalletBalance
                        })
                        .FirstOrDefault(),
                    CustomerProfile = u.CustomerProfiles
                        .Where(c => !c.IsDeleted)
                        .Select(c => new
                        {
                            c.Id,
                            c.UserId
                        })
                        .FirstOrDefault()
                })
                .ToListAsync();

            return Ok(users);
        }

        // Warn, Temporarily Block, Permanently Block, or Reactivate a User
        [HttpPatch("users/{id:int}/moderate")]
        public async Task<IActionResult> ModerateUser(int id, [FromBody] ModerateUserDto dto)
        {
            var admin = await GetCurrentAdminAsync();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted)
                ?? throw new KeyNotFoundException("User not found.");

            if (user.Role == UserRole.Admin)
                return Forbid();

            var action = dto.Action.Trim().ToLowerInvariant();
            switch (action)
            {
                case "warn":
                    user.IssueWarning();
                    break;
                case "tempblock":
                    var days = dto.BlockDays ?? 7;
                    user.AccountStatus = AccountStatus.TemporarilyBlocked;
                    user.BlockedUntil = DateTime.UtcNow.AddDays(days);
                    break;
                case "permblock":
                    user.AccountStatus = AccountStatus.PermanentlyBlocked;
                    user.BlockedUntil = null;
                    break;
                case "activate":
                case "unblock":
                    user.AccountStatus = AccountStatus.Active;
                    user.BlockedUntil = null;
                    break;
                default:
                    throw new ArgumentException("Action must be Warn, TempBlock, PermBlock, Unblock, or Activate.");
            }

            var cleanReason = InputSanitizer.CleanText(dto.Reason);
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

            admin.RecordAuditAction();

            _db.Notifications.Add(new Notification
            {
                UserId = user.Id,
                Title = $"Account Status Update: {user.AccountStatus}",
                Message = string.IsNullOrWhiteSpace(cleanReason)
                    ? $"Your account standing was updated to {user.AccountStatus}."
                    : $"Your account standing was updated to {user.AccountStatus}. Reason: {cleanReason}",
                Type = "Moderation"
            });

            _db.ActivityLogs.Add(new ActivityLog
            {
                UserId = admin.UserId,
                Action = $"AdminUserModeration:{user.AccountStatus}",
                EntityName = nameof(User),
                EntityId = user.Id,
                Details = string.IsNullOrWhiteSpace(cleanReason)
                    ? $"Updated user #{user.Id} to {user.AccountStatus}."
                    : cleanReason,
                IpAddress = ip
            });

            await _db.SaveChangesAsync();

            var revokedSessions = 0;
            if (user.AccountStatus is AccountStatus.TemporarilyBlocked or AccountStatus.PermanentlyBlocked)
            {
                revokedSessions = await _authService.RevokeAllRefreshTokensAsync(
                    user.Id,
                    ip,
                    $"Account moderated by Admin ({user.AccountStatus}).");
            }

            return Ok(new
            {
                user.Id,
                AccountStatus = user.AccountStatus.ToString(),
                user.WarningCount,
                user.BlockedUntil,
                revokedSessions
            });
        }

        // List Verification Requests (Owner CNIC or ParkingSpace listings)
        [HttpGet("verifications")]
        public async Task<IActionResult> GetVerifications([FromQuery] string status = "Pending")
        {
            var query = _db.VerificationRequests
                .AsNoTracking()
                .Include(v => v.Owner).ThenInclude(o => o.User)
                .Include(v => v.ParkingSpace)
                .Where(v => !v.IsDeleted);

            if (!string.IsNullOrWhiteSpace(status) &&
                !status.Equals("All", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse<VerificationStatus>(status, true, out var parsedStatus))
            {
                query = query.Where(v => v.Status == parsedStatus);
            }

            var items = await query
                .OrderByDescending(v => v.CreatedAt)
                .Select(v => new
                {
                    v.Id,
                    v.RequestType,
                    OwnerId = v.OwnerId,
                    OwnerName = v.Owner.User.FullName,
                    Status = v.Status.ToString(),
                    v.DocumentUrl,
                    v.AdminRemarks,
                    v.CreatedAt,
                    v.ReviewedAt,
                    Owner = new
                    {
                        v.Owner.Id,
                        v.Owner.BusinessName,
                        v.Owner.CnicNumber,
                        FullName = v.Owner.User.FullName,
                        Email = v.Owner.User.Email
                    },
                    ParkingSpace = v.ParkingSpace == null ? null : new
                    {
                        v.ParkingSpace.Id,
                        v.ParkingSpace.Title,
                        v.ParkingSpace.Area,
                        v.ParkingSpace.HourlyRate,
                        v.ParkingSpace.TotalSlots
                    }
                })
                .ToListAsync();

            return Ok(items);
        }

        // Approve or Reject Owner / ParkingSpace Verification
        [HttpPatch("verifications/{id:int}/review")]
        [HttpPatch("verifications/{id:int}")]
        public async Task<IActionResult> ReviewVerification(int id, [FromBody] ReviewVerificationDto dto)
        {
            var admin = await GetCurrentAdminAsync();
            var req = await _db.VerificationRequests
                .Include(v => v.Owner)
                .Include(v => v.ParkingSpace)
                .FirstOrDefaultAsync(v => v.Id == id && !v.IsDeleted)
                ?? throw new KeyNotFoundException("Verification request not found.");

            var cleanRemarks = InputSanitizer.CleanText(dto.Remarks);

            if (dto.Approve)
            {
                req.Approve(admin.Id, string.IsNullOrWhiteSpace(cleanRemarks) ? null : cleanRemarks);
                if (req.ParkingSpace != null)
                    req.ParkingSpace.VerificationStatus = VerificationStatus.Approved;
                else
                    req.Owner.VerificationStatus = VerificationStatus.Approved;
            }
            else
            {
                var remarks = string.IsNullOrWhiteSpace(cleanRemarks)
                    ? "Rejected during Admin review."
                    : cleanRemarks;
                req.Reject(admin.Id, remarks);

                if (req.ParkingSpace != null)
                    req.ParkingSpace.VerificationStatus = VerificationStatus.Rejected;
                else
                    req.Owner.VerificationStatus = VerificationStatus.Rejected;
            }

            admin.RecordAuditAction();

            _db.Notifications.Add(new Notification
            {
                UserId = req.Owner.UserId,
                Title = $"{req.RequestType} {req.Status}",
                Message = dto.Approve
                    ? $"Your {req.RequestType} verification has been approved."
                    : $"Your {req.RequestType} verification was rejected. Remarks: {req.AdminRemarks}",
                Type = "Verification"
            });

            _db.ActivityLogs.Add(new ActivityLog
            {
                UserId = admin.UserId,
                Action = $"Verification{req.Status}",
                EntityName = nameof(VerificationRequest),
                EntityId = req.Id,
                Details = $"{req.RequestType} #{req.Id} marked {req.Status}.",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            });

            await _db.SaveChangesAsync();
            return Ok(new { req.Id, Status = req.Status.ToString(), req.ReviewedAt });
        }

        // Approve or Reject Owner Withdrawal Requests (Refunds WalletBalance if rejected)
        [HttpPatch("withdrawals/{transactionId:int}/process")]
        public async Task<IActionResult> ProcessWithdrawal(int transactionId, [FromBody] ProcessWithdrawalDto dto)
        {
            var admin = await GetCurrentAdminAsync();
            var txn = await _db.Transactions
                .Include(t => t.Owner)
                .FirstOrDefaultAsync(t =>
                    t.Id == transactionId &&
                    !t.IsDeleted &&
                    t.Type == TransactionType.WithdrawalRequest)
                ?? throw new KeyNotFoundException("Withdrawal request not found.");

            if (txn.Status != TransactionStatus.Pending)
                throw new InvalidOperationException("Only pending withdrawal requests can be processed.");

            var cleanNotes = InputSanitizer.CleanText(dto.Notes);

            if (dto.Approve)
            {
                txn.Status = TransactionStatus.Completed;
                txn.Type = TransactionType.WithdrawalCompleted;
                txn.Notes = string.IsNullOrWhiteSpace(cleanNotes)
                    ? "Payout approved and disbursed."
                    : cleanNotes;
            }
            else
            {
                txn.Status = TransactionStatus.Rejected;
                txn.Notes = string.IsNullOrWhiteSpace(cleanNotes)
                    ? "Withdrawal rejected; funds restored to wallet."
                    : cleanNotes;

                if (txn.Owner != null)
                {
                    txn.Owner.WalletBalance += txn.Amount;
                    txn.BalanceAfter = txn.Owner.WalletBalance;
                }
            }

            admin.RecordAuditAction();

            _db.Notifications.Add(new Notification
            {
                UserId = txn.UserId,
                Title = $"Withdrawal {txn.Status}",
                Message = $"Withdrawal {txn.ReferenceCode} for PKR {txn.Amount:N2} is {txn.Status}.",
                Type = "Payout"
            });

            _db.ActivityLogs.Add(new ActivityLog
            {
                UserId = admin.UserId,
                Action = $"Withdrawal{txn.Status}",
                EntityName = nameof(Transaction),
                EntityId = txn.Id,
                Details = $"{txn.ReferenceCode} (PKR {txn.Amount:N2}) marked {txn.Status}.",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            });

            await _db.SaveChangesAsync();
            return Ok(new { txn.Id, txn.ReferenceCode, Status = txn.Status.ToString(), txn.BalanceAfter });
        }

        // Feedback / Testimonials Moderation
        [HttpGet("feedback")]
        public async Task<IActionResult> GetFeedback()
        {
            var items = await _db.Feedbacks
                .AsNoTracking()
                .Where(f => !f.IsDeleted)
                .OrderByDescending(f => f.IsFeatured)
                .ThenBy(f => f.DisplayOrder)
                .ThenByDescending(f => f.CreatedAt)
                .Select(f => new
                {
                    f.Id,
                    f.SenderName,
                    f.SenderEmail,
                    f.RoleLabel,
                    f.Rating,
                    f.Message,
                    f.IsApproved,
                    f.IsFeatured,
                    f.DisplayOrder,
                    f.FeaturedAt,
                    f.CreatedAt
                })
                .ToListAsync();

            return Ok(items);
        }

        [HttpPatch("feedback/{id:int}/feature")]
        public async Task<IActionResult> FeatureFeedback(int id, [FromBody] FeatureFeedbackDto dto)
        {
            var admin = await GetCurrentAdminAsync();
            var item = await _db.Feedbacks.FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted)
                ?? throw new KeyNotFoundException("Feedback not found.");

            if (dto.IsFeatured)
                item.FeatureOnHomepage(admin.Id, dto.DisplayOrder);
            else
                item.UnfeatureFromHomepage();

            item.IsApproved = dto.IsApproved || dto.IsFeatured;
            admin.RecordAuditAction();

            await _db.SaveChangesAsync();

            return Ok(new
            {
                item.Id,
                item.IsApproved,
                item.IsFeatured,
                item.DisplayOrder,
                item.FeaturedAt
            });
        }

        // Support Queries
        [HttpGet("queries")]
        public async Task<IActionResult> GetQueries()
        {
            var items = await _db.Queries
                .AsNoTracking()
                .Where(q => !q.IsDeleted)
                .OrderByDescending(q => q.CreatedAt)
                .Select(q => new
                {
                    q.Id,
                    q.SenderName,
                    q.SenderEmail,
                    q.Subject,
                    q.Message,
                    Status = q.Status.ToString(),
                    q.AdminReply,
                    q.ResolvedAt,
                    q.CreatedAt
                })
                .ToListAsync();

            return Ok(items);
        }

        [HttpPatch("queries/{id:int}/resolve")]
        public async Task<IActionResult> ResolveQuery(int id, [FromBody] ResolveQueryDto dto)
        {
            var admin = await GetCurrentAdminAsync();
            var query = await _db.Queries.FirstOrDefaultAsync(q => q.Id == id && !q.IsDeleted)
                ?? throw new KeyNotFoundException("Query not found.");

            var cleanReply = InputSanitizer.CleanText(dto.AdminReply);
            query.Resolve(cleanReply);
            admin.RecordAuditAction();

            await _db.SaveChangesAsync();

            return Ok(new
            {
                query.Id,
                Status = query.Status.ToString(),
                query.AdminReply,
                query.ResolvedAt
            });
        }

        // Audit Trail
        [HttpGet("activity-logs")]
        public async Task<IActionResult> GetActivityLogs([FromQuery] int take = 100, [FromQuery] string? search = null)
        {
            var limit = Math.Clamp(take, 1, 500);
            var query = _db.ActivityLogs
                .AsNoTracking()
                .Include(l => l.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(l =>
                    l.Action.Contains(term) ||
                    (l.EntityName != null && l.EntityName.Contains(term)) ||
                    (l.Details != null && l.Details.Contains(term)));
            }

            var logs = await query
                .OrderByDescending(l => l.Timestamp)
                .Take(limit)
                .Select(l => new
                {
                    l.Id,
                    l.Action,
                    l.EntityName,
                    l.EntityId,
                    l.Details,
                    l.IpAddress,
                    l.Timestamp,
                    UserEmail = l.User != null ? l.User.Email : "System"
                })
                .ToListAsync();

            return Ok(logs);
        }

        // Admin Notifications Feed
        [HttpGet("notifications")]
        public async Task<IActionResult> GetNotifications([FromQuery] int take = 50)
        {
            var userId = GetCurrentUserId();
            var limit = Math.Clamp(take, 1, 200);

            var items = await _db.Notifications
                .AsNoTracking()
                .Where(n => !n.IsDeleted && n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(limit)
                .Select(n => new
                {
                    n.Id,
                    n.Title,
                    n.Message,
                    n.Type,
                    n.IsRead,
                    n.CreatedAt
                })
                .ToListAsync();

            return Ok(items);
        }

        [HttpPatch("notifications/{id:int}/read")]
        public async Task<IActionResult> MarkNotificationRead(int id)
        {
            var userId = GetCurrentUserId();
            var note = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId && !n.IsDeleted)
                ?? throw new KeyNotFoundException("Notification not found.");

            note.MarkAsRead();
            await _db.SaveChangesAsync();
            return Ok(new { note.Id, note.IsRead });
        }

        private int GetCurrentUserId()
        {
            var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(rawId, out var userId))
                throw new UnauthorizedAccessException("Invalid Admin token.");
            return userId;
        }

        private async Task<Admin> GetCurrentAdminAsync()
        {
            var userId = GetCurrentUserId();
            return await _db.Admins.FirstOrDefaultAsync(a => a.UserId == userId && !a.IsDeleted)
                ?? throw new UnauthorizedAccessException("Admin profile not found.");
        }
    }
}