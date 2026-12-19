namespace ParkWala.API.Models
{
    public enum UserRole { Admin = 1, Owner = 2, Customer = 3 }
    public enum Gender { Male = 1, Female = 2, Other = 3, PreferNotToSay = 4 }
    public enum AccountStatus { Active = 1, Warned = 2, TemporarilyBlocked = 3, PermanentlyBlocked = 4 }
    public enum VerificationStatus { Unverified = 0, Pending = 1, Approved = 2, Rejected = 3 }
    public enum ParkingCategory { Covered = 1, OpenAir = 2, Basement = 3, Valet = 4, ResidentialDriveway = 5, CommercialLot = 6, EVCharging = 7 }
    public enum VehicleType { Car = 1, Motorcycle = 2, SUV = 3, Van = 4, Commercial = 5 }
    public enum BookingStatus { Pending = 1, Confirmed = 2, CheckedIn = 3, Completed = 4, Cancelled = 5 }
    public enum PaymentMethodType { DebitCreditCard = 1, JazzCash = 2, EasyPaisa = 3, BankTransfer = 4, CashOnArrival = 5, NayaPay = 6 }
    public enum PaymentStatus { Pending = 1, Paid = 2, Failed = 3, Refunded = 4 }
    public enum TransactionType { BookingEarning = 1, WithdrawalRequest = 2, WithdrawalCompleted = 3, Refund = 4, PlatformCommission = 5 }
    public enum TransactionStatus { Pending = 1, Completed = 2, Rejected = 3, Failed = 4 }
    public enum QueryStatus { Open = 1, InProgress = 2, Resolved = 3, Closed = 4 }
}