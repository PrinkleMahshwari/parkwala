using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParkWala.API.Data;
using ParkWala.API.DTOs;
using ParkWala.API.Middleware;
using ParkWala.API.Models;

namespace ParkWala.API.Controllers
{
    public class SubmitOwnerVerificationDto
    {
        public int? ParkingSpaceId { get; set; }

        [MaxLength(500)]
        public string? DocumentUrl { get; set; }
    }

    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Owner")]
    public class OwnerController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public OwnerController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var owner = await GetCurrentOwnerAsync();
            var spaceIds = await _db.ParkingSpaces
                .Where(s => s.OwnerId == owner.Id && !s.IsDeleted)
                .Select(s => s.Id)
                .ToListAsync();

            var totalSpaces = spaceIds.Count;
            var activeBookings = await _db.Bookings.CountAsync(b =>
                !b.IsDeleted &&
                spaceIds.Contains(b.ParkingSpaceId) &&
                (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn));

            var completedBookings = await _db.Bookings.CountAsync(b =>
                !b.IsDeleted &&
                spaceIds.Contains(b.ParkingSpaceId) &&
                b.Status == BookingStatus.Completed);

            return Ok(new
            {
                owner.Id,
                owner.BusinessName,
                owner.CnicNumber,
                VerificationStatus = owner.VerificationStatus.ToString(),
                owner.WalletBalance,
                owner.TotalEarnings,
                owner.AverageRating,
                commissionRatePercent = 15,
                listedSpaces = totalSpaces,
                totalSpaces,
                activeBookings,
                completedBookings
            });
        }

        // Update Owner business/CNIC details & automatically submit OwnerProfile verification request
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateOwnerProfile([FromBody] UpdateOwnerProfileDto dto)
        {
            var owner = await GetCurrentOwnerAsync();
            owner.BusinessName = dto.BusinessName?.Trim();
            owner.CnicNumber = dto.CnicNumber.Trim();
            if (!string.IsNullOrWhiteSpace(dto.VerificationDocumentUrl))
                owner.VerificationDocumentUrl = dto.VerificationDocumentUrl.Trim();

            if (owner.VerificationStatus != VerificationStatus.Approved)
            {
                owner.VerificationStatus = VerificationStatus.Pending;

                var hasPending = await _db.VerificationRequests.AnyAsync(v =>
                    !v.IsDeleted &&
                    v.OwnerId == owner.Id &&
                    v.ParkingSpaceId == null &&
                    v.Status == VerificationStatus.Pending);

                if (!hasPending)
                {
                    _db.VerificationRequests.Add(new VerificationRequest
                    {
                        OwnerId = owner.Id,
                        RequestType = "OwnerProfile",
                        DocumentUrl = owner.VerificationDocumentUrl,
                        Status = VerificationStatus.Pending
                    });
                }
            }

            await _db.SaveChangesAsync();

            return Ok(new
            {
                owner.Id,
                owner.BusinessName,
                owner.CnicNumber,
                owner.VerificationDocumentUrl,
                VerificationStatus = owner.VerificationStatus.ToString()
            });
        }

        // Submit Owner KYC or ParkingSpace listing for Admin approval
        [HttpPost("verifications")]
        public async Task<IActionResult> SubmitVerification([FromBody] SubmitOwnerVerificationDto dto)
        {
            var owner = await GetCurrentOwnerAsync();

            if (dto.ParkingSpaceId.HasValue && dto.ParkingSpaceId.Value > 0)
            {
                if (owner.VerificationStatus != VerificationStatus.Approved)
                    throw new ForbiddenException("Your Owner profile must be approved before submitting parking spaces.");

                var space = await _db.ParkingSpaces
                    .FirstOrDefaultAsync(s => s.Id == dto.ParkingSpaceId.Value && s.OwnerId == owner.Id && !s.IsDeleted)
                    ?? throw new KeyNotFoundException("Parking space not found.");

                space.VerificationStatus = VerificationStatus.Pending;

                _db.VerificationRequests.Add(new VerificationRequest
                {
                    OwnerId = owner.Id,
                    ParkingSpaceId = space.Id,
                    RequestType = "ParkingSpaceListing",
                    DocumentUrl = dto.DocumentUrl ?? space.ThumbnailUrl,
                    Status = VerificationStatus.Pending
                });

                await _db.SaveChangesAsync();
                return Ok(new { space.Id, VerificationStatus = space.VerificationStatus.ToString() });
            }

            if (owner.VerificationStatus != VerificationStatus.Approved)
                owner.VerificationStatus = VerificationStatus.Pending;

            if (!string.IsNullOrWhiteSpace(dto.DocumentUrl))
                owner.VerificationDocumentUrl = dto.DocumentUrl.Trim();

            var req = new VerificationRequest
            {
                OwnerId = owner.Id,
                RequestType = "OwnerProfile",
                DocumentUrl = dto.DocumentUrl ?? owner.VerificationDocumentUrl,
                Status = VerificationStatus.Pending
            };

            _db.VerificationRequests.Add(req);
            await _db.SaveChangesAsync();

            return StatusCode(StatusCodes.Status201Created, new
            {
                req.Id,
                req.RequestType,
                Status = req.Status.ToString()
            });
        }

        // Submit a ParkingSpace listing for Admin approval
        [HttpPost("spaces/submit-verification")]
        public async Task<IActionResult> SubmitSpaceVerification([FromBody] SubmitSpaceVerificationDto dto)
        {
            var owner = await GetCurrentOwnerAsync();
            if (owner.VerificationStatus != VerificationStatus.Approved)
                throw new ForbiddenException("Your Owner profile must be approved before submitting parking spaces.");

            var space = await _db.ParkingSpaces
                .FirstOrDefaultAsync(s => s.Id == dto.ParkingSpaceId && s.OwnerId == owner.Id && !s.IsDeleted)
                ?? throw new KeyNotFoundException("Parking space not found.");

            space.VerificationStatus = VerificationStatus.Pending;

            _db.VerificationRequests.Add(new VerificationRequest
            {
                OwnerId = owner.Id,
                ParkingSpaceId = space.Id,
                RequestType = "ParkingSpaceListing",
                DocumentUrl = dto.DocumentUrl ?? space.ThumbnailUrl,
                Status = VerificationStatus.Pending
            });

            await _db.SaveChangesAsync();
            return Ok(new { space.Id, VerificationStatus = space.VerificationStatus.ToString() });
        }

        [HttpGet("spaces")]
        public async Task<IActionResult> GetMySpaces()
        {
            var owner = await GetCurrentOwnerAsync();
            var spaces = await _db.ParkingSpaces
                .AsNoTracking()
                .Where(s => s.OwnerId == owner.Id && !s.IsDeleted)
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            return Ok(spaces);
        }

        [HttpGet("bookings")]
        public async Task<IActionResult> GetMySpaceBookings()
        {
            var owner = await GetCurrentOwnerAsync();
            var bookings = await _db.Bookings
                .AsNoTracking()
                .Include(b => b.ParkingSpace)
                .Include(b => b.Vehicle)
                .Include(b => b.Customer).ThenInclude(c => c.User)
                .Where(b => !b.IsDeleted && b.ParkingSpace.OwnerId == owner.Id)
                .OrderByDescending(b => b.StartTime)
                .Select(b => new
                {
                    b.Id,
                    b.ParkingSpaceId,
                    b.CustomerId,
                    ParkingSpaceTitle = b.ParkingSpace.Title,
                    CustomerName = b.Customer.User.FullName,
                    CustomerPhone = b.Customer.User.PhoneNumber,
                    Vehicle = $"{b.Vehicle.Make} {b.Vehicle.Model} ({b.Vehicle.RegistrationPlate})",
                    b.StartTime,
                    b.EndTime,
                    b.TotalHours,
                    b.TotalAmount,
                    Status = b.Status.ToString()
                })
                .ToListAsync();

            return Ok(bookings);
        }

        // Request payout from Owner WalletBalance
        [HttpPost("withdrawals")]
        public async Task<IActionResult> RequestWithdrawal([FromBody] CreateWithdrawalRequestDto dto)
        {
            var owner = await GetCurrentOwnerAsync();
            if (!owner.CanWithdraw(dto.Amount))
                throw new InvalidOperationException("Insufficient wallet balance or Owner profile is not approved.");

            var method = await _db.PaymentMethods
                .FirstOrDefaultAsync(m => m.Id == dto.PaymentMethodId && m.UserId == owner.UserId && !m.IsDeleted && m.IsActive)
                ?? throw new KeyNotFoundException("Selected payout payment method not found.");

            owner.WalletBalance -= dto.Amount;

            var txn = new Transaction
            {
                UserId = owner.UserId,
                OwnerId = owner.Id,
                PaymentMethodId = method.Id,
                Type = TransactionType.WithdrawalRequest,
                Amount = dto.Amount,
                BalanceAfter = owner.WalletBalance,
                Status = TransactionStatus.Pending,
                Notes = dto.Notes?.Trim() ?? $"Withdrawal to {method.MethodType} ({method.MaskedAccountNumber})"
            };

            _db.Transactions.Add(txn);
            await _db.SaveChangesAsync();

            return StatusCode(StatusCodes.Status201Created, new
            {
                txn.Id,
                txn.ReferenceCode,
                txn.Amount,
                txn.BalanceAfter,
                Status = txn.Status.ToString()
            });
        }

        [HttpGet("transactions")]
        public async Task<IActionResult> GetMyTransactions()
        {
            var owner = await GetCurrentOwnerAsync();
            var txns = await _db.Transactions
                .AsNoTracking()
                .Where(t => t.OwnerId == owner.Id && !t.IsDeleted)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            return Ok(txns);
        }

        private async Task<Owner> GetCurrentOwnerAsync()
        {
            var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(rawId, out var userId))
                throw new UnauthorizedAccessException("Invalid Owner token.");

            return await _db.Owners.FirstOrDefaultAsync(o => o.UserId == userId && !o.IsDeleted)
                ?? throw new KeyNotFoundException("Owner profile not found.");
        }
    }
}