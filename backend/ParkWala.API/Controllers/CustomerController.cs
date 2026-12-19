using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParkWala.API.Data;
using ParkWala.API.DTOs;
using ParkWala.API.Models;

namespace ParkWala.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Customer")]
    public class CustomerController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public CustomerController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet("dashboard")]
        public async Task<IActionResult> GetDashboard()
        {
            var customer = await GetCurrentCustomerAsync();

            var vehicleCount = await _db.Vehicles.CountAsync(v => v.CustomerId == customer.Id && !v.IsDeleted);
            var upcomingBookings = await _db.Bookings.CountAsync(b =>
                b.CustomerId == customer.Id &&
                !b.IsDeleted &&
                (b.Status == BookingStatus.Pending || b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn));

            var totalSpent = await _db.Payments
                .Where(p => p.CustomerId == customer.Id && !p.IsDeleted && p.Status == PaymentStatus.Paid)
                .SumAsync(p => (decimal?)p.Amount) ?? 0m;

            return Ok(new
            {
                customer.Id,
                customer.DrivingLicenseNumber,
                customer.PreferredArea,
                customer.TotalBookings,
                customer.AverageRating,
                vehicleCount,
                upcomingBookings,
                totalSpent
            });
        }

        [HttpPut("profile")]
        public async Task<IActionResult> UpdateCustomerProfile([FromBody] UpdateCustomerProfileDto dto)
        {
            var customer = await GetCurrentCustomerAsync();
            customer.DrivingLicenseNumber = dto.DrivingLicenseNumber?.Trim();
            customer.PreferredArea = dto.PreferredArea?.Trim();
            await _db.SaveChangesAsync();

            return Ok(new
            {
                customer.Id,
                customer.DrivingLicenseNumber,
                customer.PreferredArea
            });
        }

        [HttpGet("vehicles")]
        public async Task<IActionResult> GetMyVehicles()
        {
            var customer = await GetCurrentCustomerAsync();
            var vehicles = await _db.Vehicles
                .AsNoTracking()
                .Where(v => v.CustomerId == customer.Id && !v.IsDeleted)
                .OrderByDescending(v => v.IsDefault)
                .ThenByDescending(v => v.CreatedAt)
                .ToListAsync();

            return Ok(vehicles);
        }

        [HttpGet("bookings")]
        public async Task<IActionResult> GetMyBookings()
        {
            var customer = await GetCurrentCustomerAsync();
            var bookings = await _db.Bookings
                .AsNoTracking()
                .Include(b => b.ParkingSpace)
                .Include(b => b.Vehicle)
                .Include(b => b.Payment)
                .Where(b => b.CustomerId == customer.Id && !b.IsDeleted)
                .OrderByDescending(b => b.StartTime)
                .Select(b => new
                {
                    b.Id,
                    ParkingSpace = new
                    {
                        b.ParkingSpace.Id,
                        b.ParkingSpace.Title,
                        b.ParkingSpace.Area,
                        b.ParkingSpace.Address
                    },
                    Vehicle = $"{b.Vehicle.Make} {b.Vehicle.Model} ({b.Vehicle.RegistrationPlate})",
                    b.StartTime,
                    b.EndTime,
                    b.TotalHours,
                    b.TotalAmount,
                    Status = b.Status.ToString(),
                    PaymentStatus = b.Payment != null ? b.Payment.Status.ToString() : "Unpaid"
                })
                .ToListAsync();

            return Ok(bookings);
        }

        [HttpPatch("bookings/{bookingId:int}/cancel")]
        public async Task<IActionResult> CancelBooking(int bookingId, [FromBody] CancelBookingDto dto)
        {
            var customer = await GetCurrentCustomerAsync();
            var booking = await _db.Bookings
                .Include(b => b.ParkingSpace)
                .FirstOrDefaultAsync(b => b.Id == bookingId && b.CustomerId == customer.Id && !b.IsDeleted)
                ?? throw new KeyNotFoundException("Booking not found.");

            if (!booking.CanCancel())
                throw new InvalidOperationException($"Booking in status '{booking.Status}' cannot be cancelled.");

            booking.Status = BookingStatus.Cancelled;
            booking.CancellationReason = string.IsNullOrWhiteSpace(dto.Reason)
                ? "Cancelled by customer."
                : dto.Reason.Trim();

            booking.ParkingSpace.ReleaseSlot();
            await _db.SaveChangesAsync();

            return Ok(new
            {
                booking.Id,
                Status = booking.Status.ToString(),
                booking.CancellationReason
            });
        }

        [HttpGet("payments")]
        public async Task<IActionResult> GetMyPayments()
        {
            var customer = await GetCurrentCustomerAsync();
            var payments = await _db.Payments
                .AsNoTracking()
                .Include(p => p.ParkingSpace)
                .Where(p => p.CustomerId == customer.Id && !p.IsDeleted)
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new
                {
                    p.Id,
                    p.BookingId,
                    ParkingSpaceTitle = p.ParkingSpace.Title,
                    p.Amount,
                    Status = p.Status.ToString(),
                    p.TransactionReference,
                    p.PaidAt
                })
                .ToListAsync();

            return Ok(payments);
        }

        private async Task<Customer> GetCurrentCustomerAsync()
        {
            var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(rawId, out var userId))
                throw new UnauthorizedAccessException("Invalid Customer token.");

            return await _db.Customers.FirstOrDefaultAsync(c => c.UserId == userId && !c.IsDeleted)
                ?? throw new KeyNotFoundException("Customer profile not found.");
        }
    }
}