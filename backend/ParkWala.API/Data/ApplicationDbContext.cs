using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using ParkWala.API.Models;

namespace ParkWala.API.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<User> Users => Set<User>();
        public DbSet<Admin> Admins => Set<Admin>();
        public DbSet<Owner> Owners => Set<Owner>();
        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<ParkingSpace> ParkingSpaces => Set<ParkingSpace>();
        public DbSet<Vehicle> Vehicles => Set<Vehicle>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<Transaction> Transactions => Set<Transaction>();
        public DbSet<VerificationRequest> VerificationRequests => Set<VerificationRequest>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
        public DbSet<Feedback> Feedbacks => Set<Feedback>();
        public DbSet<Query> Queries => Set<Query>();
        public DbSet<ParkingSpaceRating> ParkingSpaceRatings => Set<ParkingSpaceRating>();
        public DbSet<OwnerRating> OwnerRatings => Set<OwnerRating>();
        public DbSet<CustomerRating> CustomerRatings => Set<CustomerRating>();

        public override Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            foreach (var entry in ChangeTracker.Entries<IAuditableEntity>())
            {
                if (entry.State == EntityState.Added)
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                else if (entry.State == EntityState.Modified)
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
            return base.SaveChangesAsync(ct);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Unique Email (Username) & GoogleId
            modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
            modelBuilder.Entity<User>().HasIndex(u => u.GoogleId).IsUnique().HasFilter("[GoogleId] IS NOT NULL");

            modelBuilder.Entity<RefreshToken>(entity =>
            {
                entity.HasIndex(rt => rt.TokenHash).IsUnique();
                entity.HasIndex(rt => new { rt.UserId, rt.ExpiresAt });

                entity.HasOne(rt => rt.User)
                      .WithMany()
                      .HasForeignKey(rt => rt.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Strictly ONE Admin enforced by Unique Index + SQL CHECK constraint
            modelBuilder.Entity<Admin>().HasIndex(a => a.UserId).IsUnique();
            modelBuilder.Entity<Admin>().HasIndex(a => a.SingletonSlot).IsUnique();
            modelBuilder.Entity<Admin>().ToTable(t =>
                t.HasCheckConstraint("CK_Admins_SingletonSlot", "[SingletonSlot] = 1"));

            // Prevent duplicate ratings per booking per reviewer
            modelBuilder.Entity<ParkingSpaceRating>()
                .HasIndex(r => new { r.BookingId, r.ReviewerUserId }).IsUnique();
            modelBuilder.Entity<OwnerRating>()
                .HasIndex(r => new { r.BookingId, r.ReviewerUserId }).IsUnique();
            modelBuilder.Entity<CustomerRating>()
                .HasIndex(r => new { r.BookingId, r.ReviewerUserId }).IsUnique();

            // 1-to-1 Booking -> Payment & Unique Ledger References
            modelBuilder.Entity<Payment>().HasIndex(p => p.BookingId).IsUnique();
            modelBuilder.Entity<Payment>().HasIndex(p => p.TransactionReference).IsUnique();
            modelBuilder.Entity<Transaction>().HasIndex(t => t.ReferenceCode).IsUnique();

            // Prevent SQL Server Multiple Cascade Paths (Error 1785)
            foreach (var fk in modelBuilder.Model.GetEntityTypes()
                .SelectMany(e => e.GetForeignKeys()))
            {
                fk.DeleteBehavior = DeleteBehavior.Restrict;
            }

            // Ensure UTC DateTimes serialize with trailing 'Z' (avoids +5h PKT shift in React)
            var utcConverter = new ValueConverter<DateTime, DateTime>(
                v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : DateTime.SpecifyKind(v, DateTimeKind.Utc),
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

            var nullableUtcConverter = new ValueConverter<DateTime?, DateTime?>(
                v => v.HasValue
                    ? (v.Value.Kind == DateTimeKind.Local ? v.Value.ToUniversalTime() : DateTime.SpecifyKind(v.Value, DateTimeKind.Utc))
                    : v,
                v => v.HasValue ? DateTime.SpecifyKind(v.Value, DateTimeKind.Utc) : v);

            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (entityType.ClrType == typeof(User) && property.Name == nameof(User.DateOfBirth))
                        continue;

                    if (property.ClrType == typeof(DateTime))
                        property.SetValueConverter(utcConverter);
                    else if (property.ClrType == typeof(DateTime?))
                        property.SetValueConverter(nullableUtcConverter);
                }
            }
        }
    }
}