using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using ParkWala.API.Models;

namespace ParkWala.API.Services
{
    public interface ITokenService
    {
        (string Token, DateTime ExpiresAt) CreateToken(
            User user,
            int? adminId = null,
            int? ownerId = null,
            int? customerId = null);

        (string RawToken, string TokenHash, DateTime ExpiresAt) CreateRefreshToken();

        string HashRefreshToken(string rawToken);
    }

    public class TokenService : ITokenService
    {
        private readonly IConfiguration _config;

        public TokenService(IConfiguration config)
        {
            _config = config;
        }

        public (string Token, DateTime ExpiresAt) CreateToken(
            User user,
            int? adminId = null,
            int? ownerId = null,
            int? customerId = null)
        {
            var jwtKey = _config["Jwt:Key"]
                ?? throw new InvalidOperationException("Jwt:Key is not configured.");

            var issuer = _config["Jwt:Issuer"] ?? "ParkWala.API";
            var audience = _config["Jwt:Audience"] ?? "ParkWala.Client";

            var rawHours = _config["Jwt:AccessTokenHours"] ?? _config["Jwt:ExpiryHours"];
            var accessTokenHours = double.TryParse(
                rawHours,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var h) && h > 0
                ? h
                : 24d;

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Name, user.FullName),
                new(ClaimTypes.Role, user.Role.ToString()),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            if (adminId.HasValue)
                claims.Add(new Claim("AdminId", adminId.Value.ToString()));
            if (ownerId.HasValue)
                claims.Add(new Claim("OwnerId", ownerId.Value.ToString()));
            if (customerId.HasValue)
                claims.Add(new Claim("CustomerId", customerId.Value.ToString()));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiresAt = DateTime.UtcNow.AddHours(accessTokenHours);

            var tokenDescriptor = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: expiresAt,
                signingCredentials: creds);

            var serialized = new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
            return (serialized, expiresAt);
        }

        public (string RawToken, string TokenHash, DateTime ExpiresAt) CreateRefreshToken()
        {
            var refreshDays = double.TryParse(
                _config["Jwt:RefreshTokenDays"],
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out var d) && d > 0
                ? d
                : 4d;

            // 64 cryptographically random bytes -> URL-safe Base64 (never stored raw in SQL)
            var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');

            var tokenHash = HashRefreshToken(rawToken);
            var expiresAt = DateTime.UtcNow.AddDays(refreshDays);

            return (rawToken, tokenHash, expiresAt);
        }

        public string HashRefreshToken(string rawToken)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken.Trim()));
            return Convert.ToHexString(hash).ToLowerInvariant(); // 64-char hex string
        }
    }
}