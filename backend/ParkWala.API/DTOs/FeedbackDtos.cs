using System.ComponentModel.DataAnnotations;

namespace ParkWala.API.DTOs
{
    public class CreateFeedbackDto
    {
        [Required, MaxLength(120)]
        public string SenderName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string SenderEmail { get; set; } = string.Empty;

        [MaxLength(60)]
        public string? RoleLabel { get; set; }

        [Required, Range(1, 5)]
        public int Rating { get; set; } = 5;

        [Required, MaxLength(1000)]
        public string Message { get; set; } = string.Empty;
    }

    public class ToggleTestimonialDto
    {
        public bool IsFeatured { get; set; }

        [Range(0, 1000)]
        public int DisplayOrder { get; set; } = 0;
    }

    public class PublicTestimonialDto
    {
        public int Id { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string RoleLabel { get; set; } = "ParkWala User";
        public int Rating { get; set; }
        public string Message { get; set; } = string.Empty;
        public DateTime? FeaturedAt { get; set; }
    }

    public class TestimonialsResponseDto
    {
        public bool HasTestimonials { get; set; }
        public string? Message { get; set; }
        public List<PublicTestimonialDto> Items { get; set; } = [];
    }

    public class AdminFeedbackDto
    {
        public int Id { get; set; }
        public int? UserId { get; set; }
        public string SourceType { get; set; } = "Public Visitor";
        public string SenderName { get; set; } = string.Empty;
        public string SenderEmail { get; set; } = string.Empty;
        public string? RoleLabel { get; set; }
        public int Rating { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool IsApproved { get; set; }
        public bool IsFeatured { get; set; }
        public int DisplayOrder { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? FeaturedAt { get; set; }
    }
}