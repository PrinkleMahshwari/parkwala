using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParkWala.API.Data;
using ParkWala.API.DTOs;
using ParkWala.API.Models;

namespace ParkWala.API.Controllers
{
    [Route("api/[controller]")]
    [Authorize]
    [ApiController]
    public class BookingsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public BookingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/Bookings
        [HttpGet]
        public async Task<ActionResult<IEnumerable<BookingSummaryDto>>> GetBookings()
        {
            var userId = GetCurrentUserId();
            var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

            var query = _context.Bookings
                .AsNoTracking()
                .Include(b => b.ParkingSpace)
                .Include(b => b.Vehicle)
                .Include(b => b.Payment)
                .Where(b => !b.IsDeleted);

            if (role.Equals("Customer", StringComparison.OrdinalIgnoreCase))
            {
                var customerId = await _context.Customers
                    .Where(c => c.UserId == userId && !c.IsDeleted)
                    .Select(c => (int?)c.Id)
                    .FirstOrDefaultAsync();

                if (customerId == null)
                    return Ok(Array.Empty<BookingSummaryDto>());

                query = query.Where(b => b.CustomerId == customerId.Value);
            }
            else if (role.Equals("Owner", StringComparison.OrdinalIgnoreCase))
            {
                var ownerId = await _context.Owners
                    .Where(o => o.UserId == userId && !o.IsDeleted)
                    .Select(o => (int?)o.Id)
                    .FirstOrDefaultAsync();

                if (ownerId == null)
                    return Ok(Array.Empty<BookingSummaryDto>());

                query = query.Where(b => b.ParkingSpace.OwnerId == ownerId.Value);
            }
            else if (!role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                return Forbid();
            }

            var items = await query
                .OrderByDescending(b => b.StartTime)
                .Select(b => new BookingSummaryDto
                {
                    Id = b.Id,
                    ParkingSpaceId = b.ParkingSpaceId,
                    ParkingSpaceTitle = b.ParkingSpace.Title,
                    VehicleId = b.VehicleId,
                    VehicleLabel = $"{b.Vehicle.Make} {b.Vehicle.Model} ({b.Vehicle.RegistrationPlate})",
                    StartTime = b.StartTime,
                    EndTime = b.EndTime,
                    TotalHours = b.TotalHours,
                    TotalAmount = b.TotalAmount,
                    Status = b.Status.ToString(),
                    PaymentStatus = b.Payment != null ? b.Payment.Status.ToString() : "Unpaid",
                    TransactionReference = b.Payment != null ? b.Payment.TransactionReference : null
                })
                .ToListAsync();

            return Ok(items);
        }

        // GET: api/Bookings/5
        [HttpGet("{id:int}")]
        public async Task<ActionResult<Booking>> GetBooking(int id)
        {
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);

            if (booking == null)
                return NotFound();

            if (!await CanAccessBookingAsync(booking))
                return Forbid();

            return Ok(booking);
        }

        // POST: api/Bookings
        [HttpPost]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<Booking>> PostBooking([FromBody] CreateBookingDto dto)
        {
            var userId = GetCurrentUserId();
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsDeleted);

            if (customer == null)
                return Forbid();

            if (dto.EndTime <= dto.StartTime)
                return BadRequest(new { message = "EndTime must be after StartTime." });

            var space = await _context.ParkingSpaces
                .FirstOrDefaultAsync(s => s.Id == dto.ParkingSpaceId && !s.IsDeleted);
            if (space == null)
                return NotFound(new { message = "Parking space not found." });

            var vehicleOwned = await _context.Vehicles
                .AnyAsync(v => v.Id == dto.VehicleId && v.CustomerId == customer.Id && !v.IsDeleted);
            if (!vehicleOwned)
                return BadRequest(new { message = "Selected vehicle does not belong to your account." });

            var hours = Math.Max(1m, Math.Ceiling((decimal)(dto.EndTime - dto.StartTime).TotalHours));
            var totalAmount = hours * space.HourlyRate;

            var booking = new Booking
            {
                CustomerId = customer.Id,
                ParkingSpaceId = space.Id,
                VehicleId = dto.VehicleId,
                StartTime = dto.StartTime,
                EndTime = dto.EndTime,
                TotalHours = hours,
                TotalAmount = totalAmount,
                Status = BookingStatus.Pending
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetBooking), new { id = booking.Id }, booking);
        }

        // PATCH: api/Bookings/5/cancel
        [HttpPatch("{id:int}/cancel")]
        public async Task<IActionResult> CancelBooking(int id, [FromBody] CancelBookingDto? dto = null)
        {
            var booking = await _context.Bookings
                .FirstOrDefaultAsync(b => b.Id == id && !b.IsDeleted);

            if (booking == null)
                return NotFound();

            if (!await CanAccessBookingAsync(booking))
                return Forbid();

            booking.Status = BookingStatus.Cancelled;
            await _context.SaveChangesAsync();

            return Ok(new { booking.Id, Status = booking.Status.ToString(), reason = dto?.Reason });
        }

        // PUT: api/Bookings/5
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PutBooking(int id, Booking booking)
        {
            if (id != booking.Id)
                return BadRequest();

            _context.Entry(booking).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.Bookings.AnyAsync(e => e.Id == id))
                    return NotFound();
                throw;
            }

            return NoContent();
        }

        // DELETE: api/Bookings/5
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteBooking(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
                return NotFound();

            booking.IsDeleted = true;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private int GetCurrentUserId()
        {
            var rawId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return int.TryParse(rawId, out var userId) ? userId : 0;
        }

        private async Task<bool> CanAccessBookingAsync(Booking booking)
        {
            var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
            if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                return true;

            var userId = GetCurrentUserId();
            if (role.Equals("Customer", StringComparison.OrdinalIgnoreCase))
            {
                return await _context.Customers
                    .AnyAsync(c => c.Id == booking.CustomerId && c.UserId == userId && !c.IsDeleted);
            }

            if (role.Equals("Owner", StringComparison.OrdinalIgnoreCase))
            {
                return await _context.ParkingSpaces
                    .AnyAsync(s => s.Id == booking.ParkingSpaceId && s.Owner.UserId == userId && !s.IsDeleted);
            }

            return false;
        }
    }
}