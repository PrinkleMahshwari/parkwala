using System.ComponentModel.DataAnnotations;
using ParkWala.API.Models;

namespace ParkWala.API.DTOs
{
    // ===== BOOKING & PAYMENT =====
    public class CreateBookingDto
    {
        [Required]
        public int ParkingSpaceId { get; set; }

        [Required]
        public int VehicleId { get; set; }

        [Required]
        public DateTime StartTime { get; set; }

        [Required]
        public DateTime EndTime { get; set; }
    }

    public class PayBookingDto
    {
        public int? PaymentMethodId { get; set; }

        [Required]
        public PaymentMethodType MethodType { get; set; } = PaymentMethodType.JazzCash;

        [MaxLength(40)]
        public string? AccountOrMobileHint { get; set; }
    }

    public class QrCheckInDto
    {
        [Required, MaxLength(300)]
        public string QrToken { get; set; } = string.Empty;
    }

    public class BookingSummaryDto
    {
        public int Id { get; set; }
        public int ParkingSpaceId { get; set; }
        public string ParkingSpaceTitle { get; set; } = string.Empty;
        public int VehicleId { get; set; }
        public string VehicleLabel { get; set; } = string.Empty;
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public decimal TotalHours { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = "Unpaid";
        public string? TransactionReference { get; set; }
    }

    public class PaymentResultDto
    {
        public int PaymentId { get; set; }
        public int BookingId { get; set; }
        public string Method { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string TransactionReference { get; set; } = string.Empty;
        public decimal GrossAmount { get; set; }
        public decimal PlatformFee { get; set; }       // 15% ParkWala share
        public decimal OwnerNetAmount { get; set; }    // 85% Owner share
        public string? QrToken { get; set; }
        public string? Message { get; set; }
    }

    // ===== VEHICLE =====
    public class UpsertVehicleDto
    {
        [Required]
        public VehicleType VehicleType { get; set; } = VehicleType.Car;

        [Required, MaxLength(25)]
        public string RegistrationPlate { get; set; } = string.Empty;

        [Required, MaxLength(60)]
        public string Make { get; set; } = string.Empty;

        [Required, MaxLength(60)]
        public string Model { get; set; } = string.Empty;

        [MaxLength(40)]
        public string? Color { get; set; }

        public bool IsDefault { get; set; } = false;
    }

    // ===== PAYMENT METHOD =====
    public class CreatePaymentMethodDto
    {
        [Required]
        public PaymentMethodType MethodType { get; set; } = PaymentMethodType.JazzCash;

        [Required, MaxLength(120)]
        public string AccountTitle { get; set; } = string.Empty;

        [Required, MaxLength(40)]
        public string MaskedAccountNumber { get; set; } = string.Empty;

        [MaxLength(80)]
        public string? ProviderName { get; set; }

        public bool IsDefault { get; set; } = false;
    }

    // ===== QUERY / SUPPORT =====
    public class CreateQueryDto
    {
        [Required, MaxLength(120)]
        public string SenderName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string SenderEmail { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required, MaxLength(2000)]
        public string Message { get; set; } = string.Empty;
    }

    public class ResolveQueryDto
    {
        [Required, MaxLength(2000)]
        public string AdminReply { get; set; } = string.Empty;
    }

    // ===== ADMIN ANALYTICS =====
    public class AreaDemandDto
    {
        public string Area { get; set; } = string.Empty;
        public int SpaceCount { get; set; }
        public int BookingCount { get; set; }
        public decimal Revenue { get; set; }
    }
}