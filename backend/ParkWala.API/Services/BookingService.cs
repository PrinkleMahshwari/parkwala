using Microsoft.EntityFrameworkCore;
using ParkWala.API.Data;
using ParkWala.API.DTOs;
using ParkWala.API.Helpers;
using ParkWala.API.Middleware;
using ParkWala.API.Models;

namespace ParkWala.API.Services
{
    public interface IBookingService
    {
        Task<BookingSummaryDto> CreateBookingAsync(int customerUserId, CreateBookingDto dto);
        Task<PaymentResultDto> PayBookingAsync(int customerUserId, int bookingId, PayBookingDto dto);
        Task<(byte[] PngBytes, string Token)> GetCheckInQrAsync(int requesterUserId, string requesterRole, int bookingId);
        Task<BookingSummaryDto> CheckInWithQrAsync(int staffUserId, string staffRole, QrCheckInDto dto);
        Task<BookingSummaryDto> CompleteBookingAsync(int staffUserId, string staffRole, int bookingId);
    }

    public class BookingService : IBookingService
    {
        private const decimal CommissionRate = 0.15m; // Hardcoded 15% ParkWala fee

        private readonly ApplicationDbContext _db;
        private readonly IServiceProvider _sp;
        private readonly IQrCodeService _qrService;
        private readonly INotificationService _notifications;
        private readonly IActivityLogService _activityLogs;
        private readonly IEmailService _email;

        public BookingService(
            ApplicationDbContext db,
            IServiceProvider sp,
            IQrCodeService qrService,
            INotificationService notifications,
            IActivityLogService activityLogs,
            IEmailService email)
        {
            _db = db;
            _sp = sp;
            _qrService = qrService;
            _notifications = notifications;
            _activityLogs = activityLogs;
            _email = email;
        }

        public async Task<BookingSummaryDto> CreateBookingAsync(int customerUserId, CreateBookingDto dto)
        {
            var startUtc = dto.StartTime.Kind == DateTimeKind.Local
                ? dto.StartTime.ToUniversalTime()
                : DateTime.SpecifyKind(dto.StartTime, DateTimeKind.Utc);
            var endUtc = dto.EndTime.Kind == DateTimeKind.Local
                ? dto.EndTime.ToUniversalTime()
                : DateTime.SpecifyKind(dto.EndTime, DateTimeKind.Utc);

            if (endUtc <= startUtc)
                throw new ArgumentException("EndTime must be after StartTime.");

            var customer = await _db.Customers
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.UserId == customerUserId && !c.IsDeleted)
                ?? throw new KeyNotFoundException("Customer profile not found.");

            var vehicle = await _db.Vehicles
                .FirstOrDefaultAsync(v => v.Id == dto.VehicleId && v.CustomerId == customer.Id && !v.IsDeleted)
                ?? throw new KeyNotFoundException("Vehicle not found for this customer.");

            var strategy = _db.Database.CreateExecutionStrategy();
            var booking = await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _db.Database.BeginTransactionAsync();

                var space = await _db.ParkingSpaces
                    .FirstOrDefaultAsync(s => s.Id == dto.ParkingSpaceId && !s.IsDeleted)
                    ?? throw new KeyNotFoundException("Parking space not found.");

                if (space.VerificationStatus != VerificationStatus.Approved || !space.IsActive)
                    throw new InvalidOperationException("Parking space is not approved or active for bookings.");

                // Check overlapping active bookings against TotalSlots
                var overlappingCount = await _db.Bookings.CountAsync(b =>
                    !b.IsDeleted &&
                    b.ParkingSpaceId == space.Id &&
                    (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn) &&
                    b.StartTime < endUtc &&
                    b.EndTime > startUtc);

                if (overlappingCount >= space.TotalSlots)
                    throw new InvalidOperationException("No parking slots are available for the selected time window.");

                if (space.AvailableSlots > 0)
                    space.ReserveSlot();

                var entity = new Booking
                {
                    CustomerId = customer.Id,
                    ParkingSpaceId = space.Id,
                    VehicleId = vehicle.Id,
                    StartTime = startUtc,
                    EndTime = endUtc,
                    Status = BookingStatus.Pending
                };
                entity.CalculateTotalAmount(space.HourlyRate);

                customer.IncrementBookingCount();

                _db.Bookings.Add(entity);
                await _db.SaveChangesAsync();
                await tx.CommitAsync();

                entity.ParkingSpace = space;
                entity.Vehicle = vehicle;
                return entity;
            });

            await _activityLogs.LogAsync(customerUserId, "BookingCreated", nameof(Booking), booking.Id,
                $"Booked '{booking.ParkingSpace.Title}' for PKR {booking.TotalAmount:N2}.");

            return MapSummary(booking, null);
        }

        public async Task<PaymentResultDto> PayBookingAsync(int customerUserId, int bookingId, PayBookingDto dto)
        {
            var customer = await _db.Customers
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.UserId == customerUserId && !c.IsDeleted)
                ?? throw new KeyNotFoundException("Customer profile not found.");

            var booking = await _db.Bookings
                .Include(b => b.ParkingSpace).ThenInclude(s => s.Owner).ThenInclude(o => o.User)
                .Include(b => b.Vehicle)
                .Include(b => b.Payment)
                .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customer.Id && !b.IsDeleted)
                ?? throw new KeyNotFoundException("Booking not found.");

            if (booking.Status == BookingStatus.Cancelled)
                throw new InvalidOperationException("Cannot pay for a cancelled booking.");

            if (booking.Payment?.Status == PaymentStatus.Paid)
                throw new InvalidOperationException("This booking has already been paid.");

            var methodType = dto.MethodType;
            int? validatedMethodId = null;
            if (dto.PaymentMethodId.HasValue)
            {
                var method = await _db.PaymentMethods
                    .FirstOrDefaultAsync(m => m.Id == dto.PaymentMethodId.Value && m.UserId == customerUserId && !m.IsDeleted && m.IsActive)
                    ?? throw new KeyNotFoundException("Selected payment method not found.");
                validatedMethodId = method.Id;
                methodType = method.MethodType;
            }

            // Cash on Arrival confirms booking without charging wallet yet
            if (methodType == PaymentMethodType.CashOnArrival)
            {
                var cashPayment = booking.Payment ?? new Payment
                {
                    BookingId = booking.Id,
                    CustomerId = customer.Id,
                    ParkingSpaceId = booking.ParkingSpaceId
                };
                cashPayment.PaymentMethodId = validatedMethodId;
                cashPayment.Amount = booking.TotalAmount;
                cashPayment.ComputeCommissionSplit(CommissionRate);
                cashPayment.Status = PaymentStatus.Pending;

                if (booking.Payment == null) _db.Payments.Add(cashPayment);
                booking.Status = BookingStatus.Confirmed;
                await _db.SaveChangesAsync();

                return new PaymentResultDto
                {
                    PaymentId = cashPayment.Id,
                    BookingId = booking.Id,
                    Method = methodType.ToString(),
                    Status = cashPayment.Status.ToString(),
                    TransactionReference = cashPayment.TransactionReference,
                    GrossAmount = cashPayment.Amount,
                    PlatformFee = cashPayment.PlatformFee,
                    OwnerNetAmount = cashPayment.OwnerNetAmount,
                    QrToken = _qrService.GenerateCheckInToken(booking),
                    Message = "Confirmed as Cash on Arrival. Payment due at check-in."
                };
            }

            // Resolve keyed sandbox processor (JazzCash | EasyPaisa | NayaPay | DebitCreditCard)
            var processor = _sp.GetKeyedService<IPaymentProcessor>(methodType.ToString())
                ?? throw new ArgumentException($"Online payment processor '{methodType}' is not enabled. Use JazzCash, EasyPaisa, NayaPay, DebitCreditCard, or CashOnArrival.");

            var gatewayResult = await processor.ChargeAsync(booking.TotalAmount, dto.AccountOrMobileHint);
            if (!gatewayResult.Succeeded)
                throw new InvalidOperationException(gatewayResult.Message);

            var strategy = _db.Database.CreateExecutionStrategy();
            var payment = await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await _db.Database.BeginTransactionAsync();

                var p = booking.Payment ?? new Payment
                {
                    BookingId = booking.Id,
                    CustomerId = customer.Id,
                    ParkingSpaceId = booking.ParkingSpaceId
                };
                p.PaymentMethodId = validatedMethodId;
                p.Amount = booking.TotalAmount;
                p.ComputeCommissionSplit(CommissionRate); // 15% PlatformFee | 85% OwnerNetAmount
                p.Status = PaymentStatus.Paid;
                p.TransactionReference = gatewayResult.Reference;
                p.PaidAt = DateTime.UtcNow;

                if (booking.Payment == null) _db.Payments.Add(p);

                booking.Status = BookingStatus.Confirmed;

                var owner = booking.ParkingSpace.Owner;
                owner.CreditEarnings(p.OwnerNetAmount);

                _db.Transactions.Add(new Transaction
                {
                    UserId = owner.UserId,
                    OwnerId = owner.Id,
                    BookingId = booking.Id,
                    PaymentMethodId = validatedMethodId,
                    Type = TransactionType.BookingEarning,
                    Amount = p.OwnerNetAmount,
                    BalanceAfter = owner.WalletBalance,
                    Status = TransactionStatus.Completed,
                    Notes = $"Net 85% earning from Booking #{booking.Id} ({methodType})."
                });

                var admin = await _db.Admins.AsNoTracking().FirstOrDefaultAsync(a => !a.IsDeleted);
                _db.Transactions.Add(new Transaction
                {
                    UserId = admin?.UserId ?? owner.UserId,
                    OwnerId = null,
                    BookingId = booking.Id,
                    Type = TransactionType.PlatformCommission,
                    Amount = p.PlatformFee,
                    BalanceAfter = 0m,
                    Status = TransactionStatus.Completed,
                    Notes = $"15% ParkWala commission from Booking #{booking.Id}."
                });

                await _db.SaveChangesAsync();
                await tx.CommitAsync();
                return p;
            });

            var qrToken = _qrService.GenerateCheckInToken(booking);

            await _notifications.CreateAsync(
                booking.ParkingSpace.Owner.UserId,
                $"Booking #{booking.Id} Paid & Confirmed",
                $"PKR {payment.OwnerNetAmount:N2} (85% net) credited to your wallet for '{booking.ParkingSpace.Title}'.",
                "Payment");

            var safeTitle = InputSanitizer.EncodeHtml(booking.ParkingSpace.Title);
            var safeReference = InputSanitizer.EncodeHtml(payment.TransactionReference);

            await _email.SendEmailAsync(
                customer.User.Email,
                customer.User.FullName,
                $"ParkWala Booking #{booking.Id} Confirmed",
                $"<p>Your booking at <strong>{safeTitle}</strong> is confirmed.</p><p>Amount Paid: PKR {payment.Amount:N2}</p><p>Ref: {safeReference}</p>");

            await _activityLogs.LogAsync(customerUserId, "BookingPaid", nameof(Payment), payment.Id,
                $"Paid PKR {payment.Amount:N2} via {methodType} (Fee: {payment.PlatformFee:N2}, Net: {payment.OwnerNetAmount:N2}).");

            return new PaymentResultDto
            {
                PaymentId = payment.Id,
                BookingId = booking.Id,
                Method = methodType.ToString(),
                Status = payment.Status.ToString(),
                TransactionReference = payment.TransactionReference,
                GrossAmount = payment.Amount,
                PlatformFee = payment.PlatformFee,
                OwnerNetAmount = payment.OwnerNetAmount,
                QrToken = qrToken,
                Message = gatewayResult.Message
            };
        }

        public async Task<(byte[] PngBytes, string Token)> GetCheckInQrAsync(int requesterUserId, string requesterRole, int bookingId)
        {
            var booking = await _db.Bookings
                .AsNoTracking()
                .Include(b => b.Customer)
                .Include(b => b.ParkingSpace).ThenInclude(s => s.Owner)
                .FirstOrDefaultAsync(b => b.Id == bookingId && !b.IsDeleted)
                ?? throw new KeyNotFoundException("Booking not found.");

            var allowed = requesterRole == "Admin"
                       || booking.Customer.UserId == requesterUserId
                       || booking.ParkingSpace.Owner.UserId == requesterUserId;

            if (!allowed)
                throw new ForbiddenException("You do not have permission to view this booking QR code.");

            if (booking.Status is not (BookingStatus.Confirmed or BookingStatus.CheckedIn))
                throw new InvalidOperationException("QR pass is only available for Confirmed or CheckedIn bookings.");

            var token = _qrService.GenerateCheckInToken(booking);
            var bytes = _qrService.RenderPng(token);
            return (bytes, token);
        }

        public async Task<BookingSummaryDto> CheckInWithQrAsync(int staffUserId, string staffRole, QrCheckInDto dto)
        {
            if (!_qrService.TryParseAndVerifyToken(dto.QrToken, out var bookingId, out var spaceId))
                throw new ArgumentException("Invalid or tampered QR check-in token.");

            var booking = await _db.Bookings
                .Include(b => b.ParkingSpace).ThenInclude(s => s.Owner)
                .Include(b => b.Vehicle)
                .Include(b => b.Payment)
                .FirstOrDefaultAsync(b => b.Id == bookingId && b.ParkingSpaceId == spaceId && !b.IsDeleted)
                ?? throw new KeyNotFoundException("Booking matching QR code was not found.");

            if (staffRole != "Admin" && booking.ParkingSpace.Owner.UserId != staffUserId)
                throw new ForbiddenException("Only the space Owner or Admin can check in this booking.");

            if (booking.Status != BookingStatus.Confirmed)
                throw new InvalidOperationException($"Booking in status '{booking.Status}' cannot be checked in.");

            booking.Status = BookingStatus.CheckedIn;
            await _db.SaveChangesAsync();

            await _activityLogs.LogAsync(staffUserId, "BookingCheckedIn", nameof(Booking), booking.Id,
                $"Checked in via QR at '{booking.ParkingSpace.Title}'.");

            return MapSummary(booking, booking.Payment);
        }

        public async Task<BookingSummaryDto> CompleteBookingAsync(int staffUserId, string staffRole, int bookingId)
        {
            var booking = await _db.Bookings
                .Include(b => b.ParkingSpace).ThenInclude(s => s.Owner)
                .Include(b => b.Vehicle)
                .Include(b => b.Payment)
                .FirstOrDefaultAsync(b => b.Id == bookingId && !b.IsDeleted)
                ?? throw new KeyNotFoundException("Booking not found.");

            if (staffRole != "Admin" && booking.ParkingSpace.Owner.UserId != staffUserId)
                throw new ForbiddenException("Only the space Owner or Admin can complete this booking.");

            if (booking.Status is not (BookingStatus.Confirmed or BookingStatus.CheckedIn))
                throw new InvalidOperationException($"Booking in status '{booking.Status}' cannot be completed.");

            booking.Status = BookingStatus.Completed;
            booking.ParkingSpace.ReleaseSlot();
            await _db.SaveChangesAsync();

            await _activityLogs.LogAsync(staffUserId, "BookingCompleted", nameof(Booking), booking.Id,
                $"Completed booking #{booking.Id}; slot released.");

            return MapSummary(booking, booking.Payment);
        }

        private static BookingSummaryDto MapSummary(Booking b, Payment? p) => new()
        {
            Id = b.Id,
            ParkingSpaceId = b.ParkingSpaceId,
            ParkingSpaceTitle = b.ParkingSpace.Title,
            VehicleId = b.VehicleId,
            VehicleLabel = b.Vehicle.GetDisplayLabel(),
            StartTime = b.StartTime,
            EndTime = b.EndTime,
            TotalHours = b.TotalHours,
            TotalAmount = b.TotalAmount,
            Status = b.Status.ToString(),
            PaymentStatus = p != null ? p.Status.ToString() : "Unpaid",
            TransactionReference = p?.TransactionReference
        };
    }
}