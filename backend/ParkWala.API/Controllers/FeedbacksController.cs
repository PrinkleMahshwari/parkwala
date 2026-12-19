using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ParkWala.API.Data;
using ParkWala.API.DTOs;
using ParkWala.API.Helpers;
using ParkWala.API.Models;

namespace ParkWala.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FeedbacksController : ControllerBase
    {
        private readonly ApplicationDbContext _db;

        public FeedbacksController(ApplicationDbContext db)
        {
            _db = db;
        }

        // PUBLIC: Homepage "What's Public Are Saying" section
        [HttpGet("testimonials")]
        [AllowAnonymous]
        public async Task<ActionResult<TestimonialsResponseDto>> GetTestimonials()
        {
            var items = await _db.Feedbacks
                .AsNoTracking()
                .Where(f => !f.IsDeleted && f.IsApproved && f.IsFeatured)
                .OrderBy(f => f.DisplayOrder)
                .ThenByDescending(f => f.FeaturedAt)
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

            if (items.Count == 0)
            {
                return Ok(new TestimonialsResponseDto
                {
                    HasTestimonials = false,
                    Message = "Currently no testimonial added.",
                    Items = []
                });
            }

            return Ok(new TestimonialsResponseDto
            {
                HasTestimonials = true,
                Message = null,
                Items = items
            });
        }

        // PUBLIC OR AUTHENTICATED: Footer form or Customer/Owner feedback submission
        [HttpPost]
        [AllowAnonymous]
        [EnableRateLimiting("public-forms")]
        public async Task<IActionResult> SubmitFeedback([FromBody] CreateFeedbackDto dto)
        {
            var senderName = InputSanitizer.CleanText(dto.SenderName);
            var message = InputSanitizer.CleanText(dto.Message);
            var rawRoleLabel = InputSanitizer.CleanText(dto.RoleLabel);

            if (string.IsNullOrWhiteSpace(senderName))
                return BadRequest(new { message = "Sender name cannot be empty or contain only HTML/script markup." });

            if (string.IsNullOrWhiteSpace(message))
                return BadRequest(new { message = "Feedback message cannot be empty or contain only HTML/script markup." });

            int? userId = null;
            string? roleLabel = string.IsNullOrWhiteSpace(rawRoleLabel) ? null : rawRoleLabel;

            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(userIdClaim, out var parsedUserId))
            {
                userId = parsedUserId;
                if (string.IsNullOrWhiteSpace(roleLabel))
                {
                    var role = User.FindFirstValue(ClaimTypes.Role);
                    roleLabel = string.IsNullOrWhiteSpace(role) ? "Registered User" : role;
                }
            }

            var feedback = new Feedback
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

            _db.Feedbacks.Add(feedback);
            await _db.SaveChangesAsync();

            return StatusCode(StatusCodes.Status201Created, new
            {
                id = feedback.Id,
                message = "Thank you for your feedback. It has been submitted for review."
            });
        }

        // ADMIN: Browse, search, filter, and sort all feedback to select testimonials
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<AdminFeedbackDto>>> GetAllForAdmin(
            [FromQuery] string? search = null,
            [FromQuery] bool? isFeatured = null,
            [FromQuery] string? source = null,
            [FromQuery] string sortBy = "newest")
        {
            var query = _db.Feedbacks
                .AsNoTracking()
                .Include(f => f.User)
                .Where(f => !f.IsDeleted);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(f =>
                    f.SenderName.Contains(term) ||
                    f.SenderEmail.Contains(term) ||
                    f.Message.Contains(term));
            }

            if (isFeatured.HasValue)
                query = query.Where(f => f.IsFeatured == isFeatured.Value);

            if (!string.IsNullOrWhiteSpace(source))
            {
                var src = source.Trim().ToLowerInvariant();
                if (src == "customer")
                    query = query.Where(f => f.User != null && f.User.Role == UserRole.Customer);
                else if (src == "owner")
                    query = query.Where(f => f.User != null && f.User.Role == UserRole.Owner);
                else if (src == "visitor")
                    query = query.Where(f => f.UserId == null);
            }

            query = (sortBy ?? "newest").ToLowerInvariant() switch
            {
                "rating" => query.OrderByDescending(f => f.Rating).ThenByDescending(f => f.CreatedAt),
                "featured" => query.OrderByDescending(f => f.IsFeatured).ThenBy(f => f.DisplayOrder).ThenByDescending(f => f.FeaturedAt),
                _ => query.OrderByDescending(f => f.CreatedAt)
            };

            var list = await query.Select(f => new AdminFeedbackDto
            {
                Id = f.Id,
                UserId = f.UserId,
                SourceType = f.User == null ? "Public Visitor" : f.User.Role.ToString(),
                SenderName = f.SenderName,
                SenderEmail = f.SenderEmail,
                RoleLabel = f.RoleLabel,
                Rating = f.Rating,
                Message = f.Message,
                IsApproved = f.IsApproved,
                IsFeatured = f.IsFeatured,
                DisplayOrder = f.DisplayOrder,
                CreatedAt = f.CreatedAt,
                FeaturedAt = f.FeaturedAt
            }).ToListAsync();

            return Ok(list);
        }

        // ADMIN: Select or remove ANY feedback as a Homepage testimonial
        [HttpPatch("{id:int}/testimonial")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleTestimonial(int id, [FromBody] ToggleTestimonialDto dto)
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdClaim, out var adminUserId))
                return Unauthorized();

            var admin = await _db.Admins.FirstOrDefaultAsync(a => a.UserId == adminUserId && !a.IsDeleted);
            if (admin == null)
                return Forbid();

            var feedback = await _db.Feedbacks.FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted);
            if (feedback == null)
                return NotFound(new { message = "Feedback not found." });

            if (dto.IsFeatured)
                feedback.FeatureOnHomepage(admin.Id, dto.DisplayOrder);
            else
                feedback.UnfeatureFromHomepage();

            admin.RecordAuditAction();

            _db.ActivityLogs.Add(new ActivityLog
            {
                UserId = adminUserId,
                Action = dto.IsFeatured ? "FeedbackFeaturedAsTestimonial" : "FeedbackUnfeatured",
                EntityName = nameof(Feedback),
                EntityId = feedback.Id,
                Details = dto.IsFeatured
                    ? $"Featured feedback #{feedback.Id} on homepage (DisplayOrder: {dto.DisplayOrder})."
                    : $"Removed feedback #{feedback.Id} from homepage testimonials.",
                IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            });

            await _db.SaveChangesAsync();

            return Ok(new
            {
                id = feedback.Id,
                isApproved = feedback.IsApproved,
                isFeatured = feedback.IsFeatured,
                displayOrder = feedback.DisplayOrder,
                featuredAt = feedback.FeaturedAt
            });
        }

        // ADMIN: Soft-delete spam or unwanted feedback
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SoftDelete(int id)
        {
            var feedback = await _db.Feedbacks.FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted);
            if (feedback == null)
                return NotFound(new { message = "Feedback not found." });

            feedback.IsDeleted = true;
            feedback.UnfeatureFromHomepage();
            await _db.SaveChangesAsync();

            return Ok(new { message = "Feedback removed." });
        }
    }
}