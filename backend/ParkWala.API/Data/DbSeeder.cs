using Microsoft.EntityFrameworkCore;
using ParkWala.API.Models;

namespace ParkWala.API.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAdminAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var logger = scope.ServiceProvider
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger("DbSeeder");

            // Synchronous EF Core call (safe guard before InitialCreate exists)
            if (!db.Database.GetMigrations().Any())
                return;

            await db.Database.MigrateAsync();

            if (await db.Admins.AnyAsync())
                return;

            var email = config["SeedAdmin:Email"]?.Trim().ToLowerInvariant();
            var password = config["SeedAdmin:Password"];

            // Safe skip if secrets are not configured (e.g., public repo clone)
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning(
                    "SeedAdmin:Email or SeedAdmin:Password not configured. Skipping Admin seed.");
                return;
            }

            if (await db.Users.AnyAsync(u => u.Email == email))
            {
                logger.LogWarning(
                    "A user with the configured SeedAdmin email already exists. Skipping Admin seed.");
                return;
            }

            var adminUser = new User
            {
                FullName = config["SeedAdmin:FullName"] ?? "ParkWala Super Admin",
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = UserRole.Admin,
                PhoneNumber = config["SeedAdmin:PhoneNumber"] ?? "+920000000000",
                Address = config["SeedAdmin:Address"] ?? "Karachi, Pakistan",
                Gender = Gender.PreferNotToSay,
                AccountStatus = AccountStatus.Active
            };

            db.Users.Add(adminUser);
            await db.SaveChangesAsync();

            db.Admins.Add(new Admin
            {
                UserId = adminUser.Id,
                SingletonSlot = 1,
                AdminTitle = config["SeedAdmin:Title"] ?? "Founder & System Administrator"
            });

            await db.SaveChangesAsync();
            logger.LogInformation("Initial Admin account seeded successfully.");
        }
    }
}