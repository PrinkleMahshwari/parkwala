using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ParkWala.API.Models
{
    public class User : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(120)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(255)]
        public string? PasswordHash { get; set; }

        [MaxLength(128)]
        public string? GoogleId { get; set; }

        [Required]
        public UserRole Role { get; set; } = UserRole.Customer;

        [Required, Phone, MaxLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Address { get; set; }

        [DataType(DataType.Date)]
        public DateTime? DateOfBirth { get; set; }

        [Required]
        public Gender Gender { get; set; } = Gender.PreferNotToSay;

        [MaxLength(500)]
        public string? ProfileImageUrl { get; set; }

        [Required]
        public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;

        [Range(0, 100)]
        public int WarningCount { get; set; } = 0;

        public DateTime? BlockedUntil { get; set; }

        public Admin? AdminProfile { get; set; }
        public ICollection<Owner> OwnerProfiles { get; set; } = new List<Owner>();
        public ICollection<Customer> CustomerProfiles { get; set; } = new List<Customer>();
        public ICollection<PaymentMethod> PaymentMethods { get; set; } = new List<PaymentMethod>();
        public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();

        public bool IsCurrentlyBlocked()
        {
            if (AccountStatus == AccountStatus.PermanentlyBlocked) return true;
            if (AccountStatus == AccountStatus.TemporarilyBlocked && BlockedUntil.HasValue)
                return BlockedUntil.Value > DateTime.UtcNow;
            return false;
        }

        public void IssueWarning()
        {
            WarningCount++;
            if (AccountStatus == AccountStatus.Active) AccountStatus = AccountStatus.Warned;
        }
    }

    public class Admin : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;

        // Enforces strictly ONE Admin row via Unique Index + SQL CHECK constraint (= 1)
        [Required, Range(1, 1)]
        public int SingletonSlot { get; set; } = 1;

        [Required, MaxLength(80)]
        public string AdminTitle { get; set; } = "Founder & System Administrator";

        public DateTime? LastAuditActionAt { get; set; }

        public void RecordAuditAction() => LastAuditActionAt = DateTime.UtcNow;
    }

    public class Owner : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;

        [MaxLength(150)]
        public string? BusinessName { get; set; }

        [Required, MaxLength(20)]
        public string CnicNumber { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? VerificationDocumentUrl { get; set; }

        [Required]
        public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Unverified;

        [Column(TypeName = "decimal(18,2)")]
        public decimal WalletBalance { get; set; } = 0m;

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalEarnings { get; set; } = 0m;

        [Column(TypeName = "decimal(3,2)")]
        public decimal AverageRating { get; set; } = 0m;

        public ICollection<ParkingSpace> ParkingSpaces { get; set; } = new List<ParkingSpace>();
        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
        public ICollection<VerificationRequest> VerificationRequests { get; set; } = new List<VerificationRequest>();
        public ICollection<OwnerRating> ReceivedRatings { get; set; } = new List<OwnerRating>();

        public void CreditEarnings(decimal netAmount)
        {
            if (netAmount <= 0) throw new ArgumentException("Amount must be positive.");
            WalletBalance += netAmount;
            TotalEarnings += netAmount;
        }

        public bool CanWithdraw(decimal amount) =>
            VerificationStatus == VerificationStatus.Approved && amount > 0 && WalletBalance >= amount;
    }

    public class Customer : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;

        [MaxLength(50)]
        public string? DrivingLicenseNumber { get; set; }

        [MaxLength(100)]
        public string? PreferredArea { get; set; }

        public int TotalBookings { get; set; } = 0;

        [Column(TypeName = "decimal(3,2)")]
        public decimal AverageRating { get; set; } = 0m;

        public ICollection<Vehicle> Vehicles { get; set; } = new List<Vehicle>();
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
        public ICollection<CustomerRating> ReceivedRatings { get; set; } = new List<CustomerRating>();

        public void IncrementBookingCount() => TotalBookings++;
    }
}