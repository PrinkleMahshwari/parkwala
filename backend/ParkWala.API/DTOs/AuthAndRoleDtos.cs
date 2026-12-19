using System.ComponentModel.DataAnnotations;
using ParkWala.API.Models;

namespace ParkWala.API.DTOs
{
    // ================= AUTH DTOs =================
    public class RegisterDto
    {
        [Required, MaxLength(120)]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required, MinLength(6), MaxLength(100)]
        public string Password { get; set; } = string.Empty;

        [Required, Phone, MaxLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        public UserRole Role { get; set; } = UserRole.Customer; // Owner (2) or Customer (3); Admin (1) is blocked

        [MaxLength(300)]
        public string? Address { get; set; }

        public DateTime? DateOfBirth { get; set; }
        public Gender Gender { get; set; } = Gender.PreferNotToSay;

        // Optional role-specific fields on sign-up
        [MaxLength(150)]
        public string? BusinessName { get; set; }

        [MaxLength(20)]
        public string? CnicNumber { get; set; }

        [MaxLength(50)]
        public string? DrivingLicenseNumber { get; set; }

        [MaxLength(100)]
        public string? PreferredArea { get; set; }
    }

    public class LoginDto
    {
        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class RefreshTokenRequestDto
    {
        [Required]
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class UpdateProfileDto
    {
        [Required, MaxLength(120)]
        public string FullName { get; set; } = string.Empty;

        [Required, Phone, MaxLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Address { get; set; }

        public DateTime? DateOfBirth { get; set; }
        public Gender Gender { get; set; } = Gender.PreferNotToSay;

        [MaxLength(500)]
        public string? ProfileImageUrl { get; set; }
    }

    public class ChangePasswordDto
    {
        [Required]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required, MinLength(6), MaxLength(100)]
        public string NewPassword { get; set; } = string.Empty;
    }

    public class AuthResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime RefreshTokenExpiresAt { get; set; }
        public UserProfileDto User { get; set; } = null!;
    }

    public class UserProfileDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? Address { get; set; }
        public DateTime? DateOfBirth { get; set; }
        public string Gender { get; set; } = string.Empty;
        public string? ProfileImageUrl { get; set; }
        public string AccountStatus { get; set; } = string.Empty;
        public int WarningCount { get; set; }
        public DateTime? BlockedUntil { get; set; }
        public int? AdminId { get; set; }
        public int? OwnerId { get; set; }
        public int? CustomerId { get; set; }
    }

    // ================= ADMIN DTOs =================
    public class ModerateUserDto
    {
        [Required]
        public string Action { get; set; } = "Warn"; // Warn | TempBlock | PermBlock | Activate

        [Range(1, 365)]
        public int? BlockDays { get; set; }

        [MaxLength(300)]
        public string? Reason { get; set; }
    }

    public class ReviewVerificationDto
    {
        public bool Approve { get; set; }

        [MaxLength(500)]
        public string? Remarks { get; set; }
    }

    public class ProcessWithdrawalDto
    {
        public bool Approve { get; set; }

        [MaxLength(300)]
        public string? Notes { get; set; }
    }

    // ================= OWNER DTOs =================
    public class UpdateOwnerProfileDto
    {
        [MaxLength(150)]
        public string? BusinessName { get; set; }

        [Required, MaxLength(20)]
        public string CnicNumber { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? VerificationDocumentUrl { get; set; }
    }

    public class SubmitSpaceVerificationDto
    {
        [Required]
        public int ParkingSpaceId { get; set; }

        [MaxLength(500)]
        public string? DocumentUrl { get; set; }
    }

    public class CreateWithdrawalRequestDto
    {
        [Required, Range(100, 1000000)]
        public decimal Amount { get; set; }

        [Required]
        public int PaymentMethodId { get; set; }

        [MaxLength(300)]
        public string? Notes { get; set; }
    }

    // ================= CUSTOMER DTOs =================
    public class UpdateCustomerProfileDto
    {
        [MaxLength(50)]
        public string? DrivingLicenseNumber { get; set; }

        [MaxLength(100)]
        public string? PreferredArea { get; set; }
    }

    public class CancelBookingDto
    {
        [MaxLength(300)]
        public string? Reason { get; set; }
    }
}