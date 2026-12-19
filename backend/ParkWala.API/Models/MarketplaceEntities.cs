using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ParkWala.API.Models
{
    public class ParkingSpace : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int OwnerId { get; set; }
        [ForeignKey(nameof(OwnerId))]
        public Owner Owner { get; set; } = null!;

        [Required, MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        [Required, MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public ParkingCategory Category { get; set; }

        [Required, MaxLength(300)]
        public string Address { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Area { get; set; } = string.Empty; // Clifton, DHA, Gulshan, Saddar

        public double? Latitude { get; set; }
        public double? Longitude { get; set; }

        [Required, Column(TypeName = "decimal(18,2)")]
        public decimal HourlyRate { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? DailyRate { get; set; }

        [Required, Range(1, 500)]
        public int TotalSlots { get; set; }

        [Required, Range(0, 500)]
        public int AvailableSlots { get; set; }

        [MaxLength(500)]
        public string? ThumbnailUrl { get; set; }

        [MaxLength(2000)]
        public string? ImageUrlsJson { get; set; }

        [Required]
        public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;

        public bool IsActive { get; set; } = true;

        [Column(TypeName = "decimal(3,2)")]
        public decimal AverageRating { get; set; } = 0m;

        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
        public ICollection<ParkingSpaceRating> Ratings { get; set; } = new List<ParkingSpaceRating>();

        public bool HasAvailableSlot() =>
            VerificationStatus == VerificationStatus.Approved && IsActive && AvailableSlots > 0;

        public void ReserveSlot()
        {
            if (AvailableSlots <= 0) throw new InvalidOperationException("No available parking slots.");
            AvailableSlots--;
        }

        public void ReleaseSlot()
        {
            if (AvailableSlots < TotalSlots) AvailableSlots++;
        }
    }

    public class Vehicle : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int CustomerId { get; set; }
        [ForeignKey(nameof(CustomerId))]
        public Customer Customer { get; set; } = null!;

        [Required]
        public VehicleType VehicleType { get; set; }

        [Required, MaxLength(25)]
        public string RegistrationPlate { get; set; } = string.Empty;

        [Required, MaxLength(60)]
        public string Make { get; set; } = string.Empty;

        [Required, MaxLength(60)]
        public string Model { get; set; } = string.Empty;

        [MaxLength(40)]
        public string? Color { get; set; }

        public bool IsDefault { get; set; } = false;

        public string GetDisplayLabel() => $"{Make} {Model} ({RegistrationPlate})";
    }

    public class Booking : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int CustomerId { get; set; }
        [ForeignKey(nameof(CustomerId))]
        public Customer Customer { get; set; } = null!;

        [Required]
        public int ParkingSpaceId { get; set; }
        [ForeignKey(nameof(ParkingSpaceId))]
        public ParkingSpace ParkingSpace { get; set; } = null!;

        [Required]
        public int VehicleId { get; set; }
        [ForeignKey(nameof(VehicleId))]
        public Vehicle Vehicle { get; set; } = null!;

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }

        [Column(TypeName = "decimal(8,2)")]
        public decimal TotalHours { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Required]
        public BookingStatus Status { get; set; } = BookingStatus.Pending;

        [MaxLength(300)]
        public string? CancellationReason { get; set; }

        public Payment? Payment { get; set; }

        public decimal CalculateTotalAmount(decimal hourlyRate)
        {
            var rawHours = (decimal)(EndTime - StartTime).TotalHours;
            TotalHours = Math.Max(1m, Math.Ceiling(rawHours));
            TotalAmount = TotalHours * hourlyRate;
            return TotalAmount;
        }

        public bool CanCancel() => Status == BookingStatus.Pending || Status == BookingStatus.Confirmed;
    }

    public class PaymentMethod : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;

        [Required]
        public PaymentMethodType MethodType { get; set; }

        [Required, MaxLength(120)]
        public string AccountTitle { get; set; } = string.Empty;

        [Required, MaxLength(40)]
        public string MaskedAccountNumber { get; set; } = string.Empty;

        [MaxLength(80)]
        public string? ProviderName { get; set; }

        public bool IsDefault { get; set; } = false;
        public bool IsActive { get; set; } = true;
    }

    public class Payment : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int BookingId { get; set; }
        [ForeignKey(nameof(BookingId))]
        public Booking Booking { get; set; } = null!;

        [Required]
        public int CustomerId { get; set; }
        [ForeignKey(nameof(CustomerId))]
        public Customer Customer { get; set; } = null!;

        [Required]
        public int ParkingSpaceId { get; set; }
        [ForeignKey(nameof(ParkingSpaceId))]
        public ParkingSpace ParkingSpace { get; set; } = null!;

        public int? PaymentMethodId { get; set; }
        [ForeignKey(nameof(PaymentMethodId))]
        public PaymentMethod? PaymentMethod { get; set; }

        [Required, Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PlatformFee { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal OwnerNetAmount { get; set; }

        [Required]
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

        [Required, MaxLength(100)]
        public string TransactionReference { get; set; } = $"PW-PAY-{Guid.NewGuid():N}"[..20].ToUpperInvariant();

        public DateTime? PaidAt { get; set; }

        // 15% ParkWala commission -> 85% OwnerNetAmount
        public void ComputeCommissionSplit(decimal commissionRate = 0.15m)
        {
            PlatformFee = Math.Round(Amount * commissionRate, 2);
            OwnerNetAmount = Amount - PlatformFee;
        }
    }

    public class Transaction : AuditableEntity
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }
        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;

        public int? OwnerId { get; set; }
        [ForeignKey(nameof(OwnerId))]
        public Owner? Owner { get; set; }

        public int? BookingId { get; set; }
        [ForeignKey(nameof(BookingId))]
        public Booking? Booking { get; set; }

        public int? PaymentMethodId { get; set; }
        [ForeignKey(nameof(PaymentMethodId))]
        public PaymentMethod? PaymentMethod { get; set; }

        [Required]
        public TransactionType Type { get; set; }

        [Required, Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal BalanceAfter { get; set; }

        [Required]
        public TransactionStatus Status { get; set; } = TransactionStatus.Pending;

        [Required, MaxLength(100)]
        public string ReferenceCode { get; set; } = $"PW-TXN-{Guid.NewGuid():N}"[..20].ToUpperInvariant();

        [MaxLength(300)]
        public string? Notes { get; set; }
    }
}