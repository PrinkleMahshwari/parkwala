using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkWala.API.DTOs;
using ParkWala.API.Services;

namespace ParkWala.API.Controllers
{
    [ApiController]
    [Route("api/booking-flow")]
    [Authorize]
    public class BookingFlowController : ControllerBase
    {
        private readonly IBookingService _bookingService;

        public BookingFlowController(IBookingService bookingService) => _bookingService = bookingService;

        [HttpPost]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<BookingSummaryDto>> CreateBooking([FromBody] CreateBookingDto dto) =>
            StatusCode(StatusCodes.Status201Created,
                await _bookingService.CreateBookingAsync(GetUserId(), dto));

        [HttpPost("{bookingId:int}/pay")]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<PaymentResultDto>> PayBooking(int bookingId, [FromBody] PayBookingDto dto) =>
            Ok(await _bookingService.PayBookingAsync(GetUserId(), bookingId, dto));

        [HttpGet("{bookingId:int}/qr")]
        public async Task<IActionResult> DownloadQrPng(int bookingId)
        {
            var (bytes, token) = await _bookingService.GetCheckInQrAsync(GetUserId(), GetRole(), bookingId);
            Response.Headers["X-ParkWala-Qr-Token"] = token;
            return File(bytes, "image/png");
        }

        [HttpPost("check-in")]
        [Authorize(Roles = "Owner,Admin")]
        public async Task<ActionResult<BookingSummaryDto>> CheckIn([FromBody] QrCheckInDto dto) =>
            Ok(await _bookingService.CheckInWithQrAsync(GetUserId(), GetRole(), dto));

        [HttpPost("{bookingId:int}/complete")]
        [Authorize(Roles = "Owner,Admin")]
        public async Task<ActionResult<BookingSummaryDto>> Complete(int bookingId) =>
            Ok(await _bookingService.CompleteBookingAsync(GetUserId(), GetRole(), bookingId));

        private int GetUserId() =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
                ? id
                : throw new UnauthorizedAccessException("Invalid user token.");

        private string GetRole() => User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
    }
}