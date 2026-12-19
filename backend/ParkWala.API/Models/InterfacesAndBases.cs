using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ParkWala.API.Models
{
    public interface IAuditableEntity
    {
        DateTime CreatedAt { get; set; }
        DateTime? UpdatedAt { get; set; }
        bool IsDeleted { get; set; }
    }

    public interface IRating
    {
        int Id { get; set; }
        int BookingId { get; set; }
        int ReviewerUserId { get; set; }
        int Score { get; set; }
        string? Comment { get; set; }
        bool ValidateScore();
    }

    public abstract class AuditableEntity : IAuditableEntity
    {
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public bool IsDeleted { get; set; } = false;
    }

    public abstract class RatingBase : AuditableEntity, IRating
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int BookingId { get; set; }
        [ForeignKey(nameof(BookingId))]
        public Booking Booking { get; set; } = null!;

        [Required]
        public int ReviewerUserId { get; set; }
        [ForeignKey(nameof(ReviewerUserId))]
        public User ReviewerUser { get; set; } = null!;

        [Required, Range(1, 5)]
        public int Score { get; set; }

        [MaxLength(600)]
        public string? Comment { get; set; }

        public bool ValidateScore() => Score >= 1 && Score <= 5;
    }
}