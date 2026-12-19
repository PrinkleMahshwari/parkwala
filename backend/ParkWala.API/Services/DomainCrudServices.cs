using Microsoft.EntityFrameworkCore;
using ParkWala.API.Data;
using ParkWala.API.DTOs;
using ParkWala.API.Helpers;
using ParkWala.API.Models;

namespace ParkWala.API.Services
{
    internal static class ServiceInput
    {
        public static string RequireClean(string? raw, string fieldName)
        {
            var cleaned = InputSanitizer.CleanText(raw);
            if (string.IsNullOrWhiteSpace(cleaned))
                throw new ArgumentException($"{fieldName} cannot be empty or contain only HTML/script markup.");
            return cleaned;
        }

        public static string? CleanOptional(string? raw)
        {
            var cleaned = InputSanitizer.CleanText(raw);
            return string.IsNullOrWhiteSpace(cleaned) ? null : cleaned;
        }
    }

    public interface IVehicleService
    {
        Task<List<Vehicle>> GetCustomerVehiclesAsync(int customerUserId);
        Task<Vehicle> AddAsync(int customerUserId, UpsertVehicleDto dto);
        Task<bool> DeleteAsync(int customerUserId, int vehicleId);
    }

    public class VehicleService : IVehicleService
    {
        private readonly ApplicationDbContext _db;
        public VehicleService(ApplicationDbContext db) => _db = db;

        public async Task<List<Vehicle>> GetCustomerVehiclesAsync(int customerUserId)
        {
            var customer = await GetCustomerAsync(customerUserId);
            return await _db.Vehicles
                .AsNoTracking()
                .Where(v => v.CustomerId == customer.Id && !v.IsDeleted)
                .OrderByDescending(v => v.IsDefault).ThenByDescending(v => v.CreatedAt)
                .ToListAsync();
        }

        public async Task<Vehicle> AddAsync(int customerUserId, UpsertVehicleDto dto)
        {
            var customer = await GetCustomerAsync(customerUserId);
            var plate = ServiceInput.RequireClean(dto.RegistrationPlate, "Registration plate").ToUpperInvariant();
            var make = ServiceInput.RequireClean(dto.Make, "Vehicle make");
            var model = ServiceInput.RequireClean(dto.Model, "Vehicle model");
            var color = ServiceInput.CleanOptional(dto.Color);

            if (dto.IsDefault)
            {
                var existing = await _db.Vehicles.Where(v => v.CustomerId == customer.Id && !v.IsDeleted && v.IsDefault).ToListAsync();
                foreach (var item in existing) item.IsDefault = false;
            }

            var vehicle = new Vehicle
            {
                CustomerId = customer.Id,
                VehicleType = dto.VehicleType,
                RegistrationPlate = plate,
                Make = make,
                Model = model,
                Color = color,
                IsDefault = dto.IsDefault
            };

            _db.Vehicles.Add(vehicle);
            await _db.SaveChangesAsync();
            return vehicle;
        }

        public async Task<bool> DeleteAsync(int customerUserId, int vehicleId)
        {
            var customer = await GetCustomerAsync(customerUserId);
            var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId && v.CustomerId == customer.Id && !v.IsDeleted);
            if (vehicle == null) return false;

            vehicle.IsDeleted = true;
            await _db.SaveChangesAsync();
            return true;
        }

        private async Task<Customer> GetCustomerAsync(int userId) =>
            await _db.Customers.FirstOrDefaultAsync(c => c.UserId == userId && !c.IsDeleted)
            ?? throw new KeyNotFoundException("Customer profile not found.");
    }

    public interface IPaymentMethodService
    {
        Task<List<PaymentMethod>> GetForUserAsync(int userId);
        Task<PaymentMethod> AddAsync(int userId, CreatePaymentMethodDto dto);
        Task<bool> DeleteAsync(int userId, int methodId);
    }

    public class PaymentMethodService : IPaymentMethodService
    {
        private readonly ApplicationDbContext _db;
        public PaymentMethodService(ApplicationDbContext db) => _db = db;

        public Task<List<PaymentMethod>> GetForUserAsync(int userId) =>
            _db.PaymentMethods
                .AsNoTracking()
                .Where(m => m.UserId == userId && !m.IsDeleted && m.IsActive)
                .OrderByDescending(m => m.IsDefault).ThenByDescending(m => m.CreatedAt)
                .ToListAsync();

        public async Task<PaymentMethod> AddAsync(int userId, CreatePaymentMethodDto dto)
        {
            var accountTitle = ServiceInput.RequireClean(dto.AccountTitle, "Account title");
            var maskedAccountNumber = ServiceInput.RequireClean(dto.MaskedAccountNumber, "Masked account number");
            var providerName = ServiceInput.CleanOptional(dto.ProviderName);

            if (dto.IsDefault)
            {
                var prev = await _db.PaymentMethods.Where(m => m.UserId == userId && !m.IsDeleted && m.IsDefault).ToListAsync();
                foreach (var p in prev) p.IsDefault = false;
            }

            var method = new PaymentMethod
            {
                UserId = userId,
                MethodType = dto.MethodType,
                AccountTitle = accountTitle,
                MaskedAccountNumber = maskedAccountNumber,
                ProviderName = providerName,
                IsDefault = dto.IsDefault,
                IsActive = true
            };

            _db.PaymentMethods.Add(method);
            await _db.SaveChangesAsync();
            return method;
        }

        public async Task<bool> DeleteAsync(int userId, int methodId)
        {
            var method = await _db.PaymentMethods.FirstOrDefaultAsync(m => m.Id == methodId && m.UserId == userId && !m.IsDeleted);
            if (method == null) return false;

            method.IsDeleted = true;
            method.IsActive = false;
            await _db.SaveChangesAsync();
            return true;
        }
    }

    public interface IFeedbackService
    {
        Task<TestimonialsResponseDto> GetTestimonialsAsync();
        Task<Feedback> SubmitAsync(CreateFeedbackDto dto, int? userId, string? userRole);
    }

    public class FeedbackService : IFeedbackService
    {
        private readonly ApplicationDbContext _db;
        public FeedbackService(ApplicationDbContext db) => _db = db;

        public async Task<TestimonialsResponseDto> GetTestimonialsAsync()
        {
            var items = await _db.Feedbacks
                .AsNoTracking()
                .Where(f => !f.IsDeleted && f.IsApproved && f.IsFeatured)
                .OrderBy(f => f.DisplayOrder).ThenByDescending(f => f.FeaturedAt)
                .Select(f => new PublicTestimonialDto
                {
                    Id = f.Id,
                    SenderName = f.SenderName,
                    RoleLabel = string.IsNullOrWhiteSpace(f.RoleLabel) ? "ParkWala User" : f.RoleLabel,
                    Rating = f.Rating,
                    Message = f.Message,
                    FeaturedAt = f.FeaturedAt
                })
                .ToListAsync();

            return items.Count == 0
                ? new TestimonialsResponseDto { HasTestimonials = false, Message = "Currently no testimonial added.", Items = [] }
                : new TestimonialsResponseDto { HasTestimonials = true, Message = null, Items = items };
        }

        public async Task<Feedback> SubmitAsync(CreateFeedbackDto dto, int? userId, string? userRole)
        {
            var senderName = ServiceInput.RequireClean(dto.SenderName, "Sender name");
            var message = ServiceInput.RequireClean(dto.Message, "Feedback message");
            var cleanedRoleLabel = ServiceInput.CleanOptional(dto.RoleLabel);

            var roleLabel = cleanedRoleLabel
                ?? (userId.HasValue ? (string.IsNullOrWhiteSpace(userRole) ? "Registered User" : userRole) : null);

            var entity = new Feedback
            {
                UserId = userId,
                SenderName = senderName,
                SenderEmail = dto.SenderEmail.Trim().ToLowerInvariant(),
                RoleLabel = roleLabel,
                Rating = dto.Rating,
                Message = message,
                IsApproved = false,
                IsFeatured = false,
                DisplayOrder = 0
            };

            _db.Feedbacks.Add(entity);
            await _db.SaveChangesAsync();
            return entity;
        }
    }

    public interface IQueryService
    {
        Task<Query> SubmitAsync(CreateQueryDto dto, int? userId);
        Task<List<Query>> GetAllAsync(QueryStatus? status = null);
        Task<Query> ResolveAsync(int queryId, ResolveQueryDto dto);
    }

    public class QueryService : IQueryService
    {
        private readonly ApplicationDbContext _db;
        public QueryService(ApplicationDbContext db) => _db = db;

        public async Task<Query> SubmitAsync(CreateQueryDto dto, int? userId)
        {
            var q = new Query
            {
                UserId = userId,
                SenderName = ServiceInput.RequireClean(dto.SenderName, "Sender name"),
                SenderEmail = dto.SenderEmail.Trim().ToLowerInvariant(),
                Subject = ServiceInput.RequireClean(dto.Subject, "Subject"),
                Message = ServiceInput.RequireClean(dto.Message, "Message"),
                Status = QueryStatus.Open
            };

            _db.Queries.Add(q);
            await _db.SaveChangesAsync();
            return q;
        }

        public Task<List<Query>> GetAllAsync(QueryStatus? status = null)
        {
            var q = _db.Queries.AsNoTracking().Where(x => !x.IsDeleted);
            if (status.HasValue) q = q.Where(x => x.Status == status.Value);
            return q.OrderByDescending(x => x.CreatedAt).ToListAsync();
        }

        public async Task<Query> ResolveAsync(int queryId, ResolveQueryDto dto)
        {
            var q = await _db.Queries.FirstOrDefaultAsync(x => x.Id == queryId && !x.IsDeleted)
                ?? throw new KeyNotFoundException("Query not found.");

            var cleanReply = ServiceInput.RequireClean(dto.AdminReply, "Admin reply");
            q.Resolve(cleanReply);
            await _db.SaveChangesAsync();
            return q;
        }
    }

    public interface IAdminAnalyticsService
    {
        Task<List<AreaDemandDto>> GetAreaDemandAsync();
    }

    public class AdminAnalyticsService : IAdminAnalyticsService
    {
        private readonly ApplicationDbContext _db;
        public AdminAnalyticsService(ApplicationDbContext db) => _db = db;

        public async Task<List<AreaDemandDto>> GetAreaDemandAsync()
        {
            return await _db.ParkingSpaces
                .AsNoTracking()
                .Where(s => !s.IsDeleted)
                .GroupBy(s => s.Area)
                .Select(g => new AreaDemandDto
                {
                    Area = g.Key,
                    SpaceCount = g.Count(),
                    BookingCount = g.SelectMany(s => s.Bookings).Count(b => !b.IsDeleted),
                    Revenue = g.SelectMany(s => s.Bookings)
                        .Where(b => !b.IsDeleted && b.Payment != null && b.Payment.Status == PaymentStatus.Paid)
                        .Sum(b => (decimal?)b.Payment!.Amount) ?? 0m
                })
                .OrderByDescending(x => x.Revenue)
                .ToListAsync();
        }
    }
}