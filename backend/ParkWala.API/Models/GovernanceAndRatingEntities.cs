using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ParkWala.API.Models
{
    public class VerificationRequest : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int OwnerId { get; set; }
        [ForeignKey(nameof(OwnerId))]
        public Owner Owner { get; set; } = null!;

        public int? ParkingSpaceId { get; set; }
        [ForeignKey(nameof(ParkingSpaceId))]
        public ParkingSpace? ParkingSpace { get; set; }

        [Required, MaxLength(50)]
        public string RequestType { get; set; } = "OwnerProfile"; // OwnerProfile | ParkingSpaceListing

        [MaxLength(500)]
        public string? DocumentUrl { get; set; }

        [Required]
        public VerificationStatus Status { get; set; } = VerificationStatus.Pending;

        [MaxLength(500)]
        public string? AdminRemarks { get; set; }

        public int? ReviewedByAdminId { get; set; }
        [ForeignKey(nameof(ReviewedByAdminId))]
        public Admin? ReviewedByAdmin { get; set; }

        public DateTime? ReviewedAt { get; set; }

        public void Approve(int adminId, string? remarks = null)
        {
            Status = VerificationStatus.Approved;
            ReviewedByAdminId = adminId;
            AdminRemarks = remarks;
            ReviewedAt = DateTime.UtcNow;
        }

        public void Reject(int adminId, string remarks)
        {
            Status = VerificationStatus.Rejected;
            ReviewedByAdminId = adminId;
            AdminRemarks = remarks;
            ReviewedAt = DateTime.UtcNow;
        }
    }

    public class Notification : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;

        [Required, MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required, MaxLength(600)]
        public string Message { get; set; } = string.Empty;

        [Required, MaxLength(50)]
        public string Type { get; set; } = "System";

        public bool IsRead { get; set; } = false;

        public void MarkAsRead() => IsRead = true;
    }

    public class ActivityLog
    {
        [Key]
        public int Id { get; set; }

        public int? UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }

        [Required, MaxLength(100)]
        public string Action { get; set; } = string.Empty;

        [MaxLength(80)]
        public string? EntityName { get; set; }

        public int? EntityId { get; set; }

        [MaxLength(1000)]
        public string? Details { get; set; }

        [MaxLength(64)]
        public string? IpAddress { get; set; }

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }

    public class Feedback : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        // Nullable: populated if a logged-in Customer/Owner submits feedback; null for public footer visitors
        public int? UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }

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

        public bool IsApproved { get; set; } = false;
        public bool IsFeatured { get; set; } = false;

        [Range(0, 1000)]
        public int DisplayOrder { get; set; } = 0;

        public DateTime? FeaturedAt { get; set; }

        public int? ApprovedByAdminId { get; set; }
        [ForeignKey(nameof(ApprovedByAdminId))]
        public Admin? ApprovedByAdmin { get; set; }

        public void FeatureOnHomepage(int adminId, int displayOrder = 0)
        {
            IsApproved = true;
            IsFeatured = true;
            ApprovedByAdminId = adminId;
            FeaturedAt = DateTime.UtcNow;
            DisplayOrder = displayOrder;
        }

        public void UnfeatureFromHomepage()
        {
            IsFeatured = false;
            FeaturedAt = null;
            DisplayOrder = 0;
        }
    }

    public class Query : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        public int? UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User? User { get; set; }

        [Required, MaxLength(120)]
        public string SenderName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string SenderEmail { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required, MaxLength(2000)]
        public string Message { get; set; } = string.Empty;

        [Required]
        public QueryStatus Status { get; set; } = QueryStatus.Open;

        [MaxLength(2000)]
        public string? AdminReply { get; set; }

        public DateTime? ResolvedAt { get; set; }

        public void Resolve(string reply)
        {
            AdminReply = reply;
            Status = QueryStatus.Resolved;
            ResolvedAt = DateTime.UtcNow;
        }
    }

    // 3 Separate Concrete Rating Tables Inheriting RatingBase (IRating)
    public class ParkingSpaceRating : RatingBase
    {
        [Required]
        public int ParkingSpaceId { get; set; }
        [ForeignKey(nameof(ParkingSpaceId))]
        public ParkingSpace ParkingSpace { get; set; } = null!;
    }

    public class OwnerRating : RatingBase
    {
        [Required]
        public int OwnerId { get; set; }
        [ForeignKey(nameof(OwnerId))]
        public Owner Owner { get; set; } = null!;
    }

    public class CustomerRating : RatingBase
    {
        [Required]
        public int CustomerId { get; set; }
        [ForeignKey(nameof(CustomerId))]
        public Customer Customer { get; set; } = null!;
    }
}