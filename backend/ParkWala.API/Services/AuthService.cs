using Microsoft.EntityFrameworkCore;
using ParkWala.API.Data;
using ParkWala.API.DTOs;
using ParkWala.API.Middleware;
using ParkWala.API.Models;

namespace ParkWala.API.Services
{
    public interface IAuthService
    {
        Task<AuthResponseDto> RegisterAsync(RegisterDto dto, string? ipAddress);
        Task<AuthResponseDto> LoginAsync(LoginDto dto, string? ipAddress);
        Task<AuthResponseDto> LoginOrRegisterGoogleAsync(
            string googleId,
            string email,
            string fullName,
            string? avatarUrl,
            UserRole requestedRole,
            string? ipAddress);
        Task<AuthResponseDto> RefreshTokenAsync(string rawRefreshToken, string? ipAddress);
        Task RevokeRefreshTokenAsync(string rawRefreshToken, string? ipAddress, string reason = "User logged out.");
        Task<int> RevokeAllRefreshTokensAsync(int userId, string? ipAddress, string reason = "Logged out from all devices.");
        Task<UserProfileDto> GetProfileAsync(int userId);
        Task<UserProfileDto> UpdateProfileAsync(int userId, UpdateProfileDto dto);
        Task ChangePasswordAsync(int userId, ChangePasswordDto dto, string? ipAddress = null);
    }

    public class AuthService : IAuthService
    {
        private readonly ApplicationDbContext _db;
        private readonly ITokenService _tokenService;

        public AuthService(ApplicationDbContext db, ITokenService tokenService)
        {
            _db = db;
            _tokenService = tokenService;
        }

        public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto, string? ipAddress)
        {
            if (dto.Role == UserRole.Admin)
                throw new ForbiddenException("Admin registration is forbidden. Only one system Admin is permitted.");

            if (dto.Role is not (UserRole.Owner or UserRole.Customer))
                throw new ArgumentException("Role must be either Owner or Customer.");

            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            if (await _db.Users.AnyAsync(u => u.Email == normalizedEmail))
                throw new InvalidOperationException("An account with this email already exists.");

            var user = new User
            {
                FullName = dto.FullName.Trim(),
                Email = normalizedEmail,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = dto.Role,
                PhoneNumber = dto.PhoneNumber.Trim(),
                Address = dto.Address?.Trim(),
                DateOfBirth = dto.DateOfBirth,
                Gender = dto.Gender,
                AccountStatus = AccountStatus.Active
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            int? ownerId = null;
            int? customerId = null;

            if (dto.Role == UserRole.Owner)
            {
                var owner = new Owner
                {
                    UserId = user.Id,
                    BusinessName = dto.BusinessName?.Trim(),
                    CnicNumber = dto.CnicNumber?.Trim() ?? string.Empty,
                    VerificationStatus = VerificationStatus.Unverified
                };
                _db.Owners.Add(owner);
                await _db.SaveChangesAsync();
                ownerId = owner.Id;
            }
            else
            {
                var customer = new Customer
                {
                    UserId = user.Id,
                    DrivingLicenseNumber = dto.DrivingLicenseNumber?.Trim(),
                    PreferredArea = dto.PreferredArea?.Trim()
                };
                _db.Customers.Add(customer);
                await _db.SaveChangesAsync();
                customerId = customer.Id;
            }

            _db.ActivityLogs.Add(new ActivityLog
            {
                UserId = user.Id,
                Action = "UserRegistered",
                EntityName = nameof(User),
                EntityId = user.Id,
                Details = $"Registered as {user.Role} via Email.",
                IpAddress = ipAddress
            });

            return await BuildAuthResponseAsync(user, null, ownerId, customerId, ipAddress);
        }

        public async Task<AuthResponseDto> LoginAsync(LoginDto dto, string? ipAddress)
        {
            var normalizedEmail = dto.Email.Trim().ToLowerInvariant();
            var user = await LoadFullUserByEmailAsync(normalizedEmail)
                ?? throw new UnauthorizedAccessException("Invalid email or password.");

            if (string.IsNullOrWhiteSpace(user.PasswordHash) ||
                !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            {
                throw new UnauthorizedAccessException("Invalid email or password.");
            }

            await EnforceAccountStandingAsync(user);

            _db.ActivityLogs.Add(new ActivityLog
            {
                UserId = user.Id,
                Action = "UserLoggedIn",
                EntityName = nameof(User),
                EntityId = user.Id,
                Details = $"Logged in as {user.Role}.",
                IpAddress = ipAddress
            });

            return await BuildAuthResponseAsync(
                user,
                user.AdminProfile?.Id,
                user.OwnerProfiles.FirstOrDefault(o => !o.IsDeleted)?.Id,
                user.CustomerProfiles.FirstOrDefault(c => !c.IsDeleted)?.Id,
                ipAddress);
        }

        public async Task<AuthResponseDto> LoginOrRegisterGoogleAsync(
            string googleId,
            string email,
            string fullName,
            string? avatarUrl,
            UserRole requestedRole,
            string? ipAddress)
        {
            if (requestedRole == UserRole.Admin)
                requestedRole = UserRole.Customer;

            var normalizedEmail = email.Trim().ToLowerInvariant();
            var user = await _db.Users
                .Include(u => u.AdminProfile)
                .Include(u => u.OwnerProfiles)
                .Include(u => u.CustomerProfiles)
                .FirstOrDefaultAsync(u => !u.IsDeleted && (u.GoogleId == googleId || u.Email == normalizedEmail));

            if (user == null)
            {
                user = new User
                {
                    FullName = string.IsNullOrWhiteSpace(fullName) ? normalizedEmail : fullName.Trim(),
                    Email = normalizedEmail,
                    GoogleId = googleId,
                    ProfileImageUrl = avatarUrl,
                    Role = requestedRole,
                    PhoneNumber = "+920000000000", // User can update real phone in /api/auth/profile
                    Gender = Gender.PreferNotToSay,
                    AccountStatus = AccountStatus.Active
                };
                _db.Users.Add(user);
                await _db.SaveChangesAsync();

                if (requestedRole == UserRole.Owner)
                {
                    var owner = new Owner
                    {
                        UserId = user.Id,
                        CnicNumber = string.Empty,
                        VerificationStatus = VerificationStatus.Unverified
                    };
                    _db.Owners.Add(owner);
                    await _db.SaveChangesAsync();
                    user.OwnerProfiles.Add(owner);
                }
                else
                {
                    var customer = new Customer { UserId = user.Id };
                    _db.Customers.Add(customer);
                    await _db.SaveChangesAsync();
                    user.CustomerProfiles.Add(customer);
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(user.GoogleId))
                    user.GoogleId = googleId;

                if (string.IsNullOrWhiteSpace(user.ProfileImageUrl) && !string.IsNullOrWhiteSpace(avatarUrl))
                    user.ProfileImageUrl = avatarUrl;

                await EnforceAccountStandingAsync(user);
            }

            _db.ActivityLogs.Add(new ActivityLog
            {
                UserId = user.Id,
                Action = "GoogleOAuthLogin",
                EntityName = nameof(User),
                EntityId = user.Id,
                Details = $"Authenticated via Google OAuth as {user.Role}.",
                IpAddress = ipAddress
            });

            return await BuildAuthResponseAsync(
                user,
                user.AdminProfile?.Id,
                user.OwnerProfiles.FirstOrDefault(o => !o.IsDeleted)?.Id,
                user.CustomerProfiles.FirstOrDefault(c => !c.IsDeleted)?.Id,
                ipAddress);
        }

        public async Task<AuthResponseDto> RefreshTokenAsync(string rawRefreshToken, string? ipAddress)
        {
            if (string.IsNullOrWhiteSpace(rawRefreshToken))
                throw new UnauthorizedAccessException("Refresh token is required.");

            var hash = _tokenService.HashRefreshToken(rawRefreshToken);
            var existing = await _db.RefreshTokens
                .Include(rt => rt.User).ThenInclude(u => u.AdminProfile)
                .Include(rt => rt.User).ThenInclude(u => u.OwnerProfiles)
                .Include(rt => rt.User).ThenInclude(u => u.CustomerProfiles)
                .FirstOrDefaultAsync(rt => rt.TokenHash == hash);

            if (existing == null)
                throw new UnauthorizedAccessException("Invalid refresh token.");

            // Reuse detection: replay of a revoked token invalidates all active sessions for this user
            if (existing.IsRevoked)
            {
                _db.ActivityLogs.Add(new ActivityLog
                {
                    UserId = existing.UserId,
                    Action = "RefreshTokenReuseDetected",
                    EntityName = nameof(RefreshToken),
                    EntityId = existing.Id,
                    Details = "Revoked refresh token was replayed; all active sessions revoked.",
                    IpAddress = ipAddress
                });
                await RevokeAllRefreshTokensAsync(
                    existing.UserId,
                    ipAddress,
                    "Suspicious refresh token reuse detected.");
                throw new UnauthorizedAccessException("Refresh token has already been used or revoked. Please log in again.");
            }

            if (existing.IsExpired)
                throw new UnauthorizedAccessException("Refresh token has expired. Please log in again.");

            var user = existing.User;
            if (user.IsDeleted)
            {
                await RevokeAllRefreshTokensAsync(user.Id, ipAddress, "Account deleted.");
                throw new UnauthorizedAccessException("This account is no longer active.");
            }

            try
            {
                await EnforceAccountStandingAsync(user);
            }
            catch (ForbiddenException)
            {
                await RevokeAllRefreshTokensAsync(user.Id, ipAddress, "Account blocked.");
                throw;
            }

            // Rotate: revoke current token and link it to the replacement hash
            var (newRawRefresh, newRefreshHash, newRefreshExpiresAt) = _tokenService.CreateRefreshToken();
            existing.RevokedAt = DateTime.UtcNow;
            existing.RevokedByIp = ipAddress;
            existing.ReplacedByTokenHash = newRefreshHash;
            existing.RevokeReason = "Rotated";

            _db.RefreshTokens.Add(new RefreshToken
            {
                UserId = user.Id,
                TokenHash = newRefreshHash,
                ExpiresAt = newRefreshExpiresAt,
                CreatedByIp = ipAddress
            });

            await PruneExpiredTokensAsync(user.Id);
            await _db.SaveChangesAsync();

            var adminId = user.AdminProfile?.Id;
            var ownerId = user.OwnerProfiles.FirstOrDefault(o => !o.IsDeleted)?.Id;
            var customerId = user.CustomerProfiles.FirstOrDefault(c => !c.IsDeleted)?.Id;
            var (accessToken, accessExpiresAt) = _tokenService.CreateToken(user, adminId, ownerId, customerId);

            return new AuthResponseDto
            {
                Token = accessToken,
                ExpiresAt = accessExpiresAt,
                RefreshToken = newRawRefresh,
                RefreshTokenExpiresAt = newRefreshExpiresAt,
                User = MapUserProfile(user, adminId, ownerId, customerId)
            };
        }

        public async Task RevokeRefreshTokenAsync(
            string rawRefreshToken,
            string? ipAddress,
            string reason = "User logged out.")
        {
            if (string.IsNullOrWhiteSpace(rawRefreshToken)) return;

            var hash = _tokenService.HashRefreshToken(rawRefreshToken);
            var existing = await _db.RefreshTokens.FirstOrDefaultAsync(rt => rt.TokenHash == hash);
            if (existing == null || existing.IsRevoked) return;

            existing.RevokedAt = DateTime.UtcNow;
            existing.RevokedByIp = ipAddress;
            existing.RevokeReason = reason;
            await _db.SaveChangesAsync();
        }

        public async Task<int> RevokeAllRefreshTokensAsync(
            int userId,
            string? ipAddress,
            string reason = "Logged out from all devices.")
        {
            var now = DateTime.UtcNow;
            var activeTokens = await _db.RefreshTokens
                .Where(rt => rt.UserId == userId && rt.RevokedAt == null && rt.ExpiresAt > now)
                .ToListAsync();

            foreach (var token in activeTokens)
            {
                token.RevokedAt = now;
                token.RevokedByIp = ipAddress;
                token.RevokeReason = reason;
            }

            await _db.SaveChangesAsync();
            return activeTokens.Count;
        }

        public async Task<UserProfileDto> GetProfileAsync(int userId)
        {
            var user = await _db.Users
                .AsNoTracking()
                .Include(u => u.AdminProfile)
                .Include(u => u.OwnerProfiles)
                .Include(u => u.CustomerProfiles)
                .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted)
                ?? throw new KeyNotFoundException("User account not found.");

            return MapUserProfile(
                user,
                user.AdminProfile?.Id,
                user.OwnerProfiles.FirstOrDefault(o => !o.IsDeleted)?.Id,
                user.CustomerProfiles.FirstOrDefault(c => !c.IsDeleted)?.Id);
        }

        public async Task<UserProfileDto> UpdateProfileAsync(int userId, UpdateProfileDto dto)
        {
            var user = await _db.Users
                .Include(u => u.AdminProfile)
                .Include(u => u.OwnerProfiles)
                .Include(u => u.CustomerProfiles)
                .FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted)
                ?? throw new KeyNotFoundException("User account not found.");

            user.FullName = dto.FullName.Trim();
            user.PhoneNumber = dto.PhoneNumber.Trim();
            user.Address = dto.Address?.Trim();
            user.DateOfBirth = dto.DateOfBirth;
            user.Gender = dto.Gender;
            if (!string.IsNullOrWhiteSpace(dto.ProfileImageUrl))
                user.ProfileImageUrl = dto.ProfileImageUrl.Trim();

            await _db.SaveChangesAsync();

            return MapUserProfile(
                user,
                user.AdminProfile?.Id,
                user.OwnerProfiles.FirstOrDefault(o => !o.IsDeleted)?.Id,
                user.CustomerProfiles.FirstOrDefault(c => !c.IsDeleted)?.Id);
        }

        public async Task ChangePasswordAsync(int userId, ChangePasswordDto dto, string? ipAddress = null)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted)
                ?? throw new KeyNotFoundException("User account not found.");

            if (string.IsNullOrWhiteSpace(user.PasswordHash) ||
                !BCrypt.Net.BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            {
                throw new UnauthorizedAccessException("Current password is incorrect.");
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            // Force re-login on other devices after a password change
            await RevokeAllRefreshTokensAsync(user.Id, ipAddress, "Password changed.");
        }

        private async Task<User?> LoadFullUserByEmailAsync(string normalizedEmail)
        {
            return await _db.Users
                .Include(u => u.AdminProfile)
                .Include(u => u.OwnerProfiles)
                .Include(u => u.CustomerProfiles)
                .FirstOrDefaultAsync(u => !u.IsDeleted && u.Email == normalizedEmail);
        }

        private async Task EnforceAccountStandingAsync(User user)
        {
            // Automatically lift expired temporary blocks
            if (user.AccountStatus == AccountStatus.TemporarilyBlocked &&
                user.BlockedUntil.HasValue &&
                user.BlockedUntil.Value <= DateTime.UtcNow)
            {
                user.AccountStatus = user.WarningCount > 0 ? AccountStatus.Warned : AccountStatus.Active;
                user.BlockedUntil = null;
                await _db.SaveChangesAsync();
                return;
            }

            if (user.IsCurrentlyBlocked())
            {
                var reason = user.AccountStatus == AccountStatus.PermanentlyBlocked
                    ? "Your account has been permanently blocked by the administrator."
                    : $"Your account is temporarily blocked until {user.BlockedUntil:yyyy-MM-dd HH:mm} UTC.";
                throw new ForbiddenException(reason);
            }
        }

        private async Task<AuthResponseDto> BuildAuthResponseAsync(
            User user,
            int? adminId,
            int? ownerId,
            int? customerId,
            string? ipAddress)
        {
            var (accessToken, accessExpiresAt) = _tokenService.CreateToken(user, adminId, ownerId, customerId);
            var (rawRefresh, refreshHash, refreshExpiresAt) = _tokenService.CreateRefreshToken();

            _db.RefreshTokens.Add(new RefreshToken
            {
                UserId = user.Id,
                TokenHash = refreshHash,
                ExpiresAt = refreshExpiresAt,
                CreatedByIp = ipAddress
            });

            await PruneExpiredTokensAsync(user.Id);
            await _db.SaveChangesAsync();

            return new AuthResponseDto
            {
                Token = accessToken,
                ExpiresAt = accessExpiresAt,
                RefreshToken = rawRefresh,
                RefreshTokenExpiresAt = refreshExpiresAt,
                User = MapUserProfile(user, adminId, ownerId, customerId)
            };
        }

        private async Task PruneExpiredTokensAsync(int userId)
        {
            var now = DateTime.UtcNow;
            var expired = await _db.RefreshTokens
                .Where(rt => rt.UserId == userId && rt.ExpiresAt <= now)
                .ToListAsync();

            if (expired.Count > 0)
                _db.RefreshTokens.RemoveRange(expired);
        }

        private static UserProfileDto MapUserProfile(User user, int? adminId, int? ownerId, int? customerId) =>
            new()
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role.ToString(),
                PhoneNumber = user.PhoneNumber,
                Address = user.Address,
                DateOfBirth = user.DateOfBirth,
                Gender = user.Gender.ToString(),
                ProfileImageUrl = user.ProfileImageUrl,
                AccountStatus = user.AccountStatus.ToString(),
                WarningCount = user.WarningCount,
                BlockedUntil = user.BlockedUntil,
                AdminId = adminId,
                OwnerId = ownerId,
                CustomerId = customerId
            };
    }
}