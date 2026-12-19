using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ParkWala.API.DTOs;
using ParkWala.API.Models;
using ParkWala.API.Services;

namespace ParkWala.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IConfiguration _config;

        public AuthController(IAuthService authService, IConfiguration config)
        {
            _authService = authService;
            _config = config;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterDto dto)
        {
            var result = await _authService.RegisterAsync(dto, GetClientIp());
            return StatusCode(StatusCodes.Status201Created, result);
        }

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto dto)
        {
            var result = await _authService.LoginAsync(dto, GetClientIp());
            return Ok(result);
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult<AuthResponseDto>> Refresh([FromBody] RefreshTokenRequestDto dto)
        {
            var result = await _authService.RefreshTokenAsync(dto.RefreshToken, GetClientIp());
            return Ok(result);
        }

        // AllowAnonymous so clients can revoke their 4-day refresh token even after the 24h access token expired
        [HttpPost("logout")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequestDto dto)
        {
            await _authService.RevokeRefreshTokenAsync(dto.RefreshToken, GetClientIp());
            return Ok(new { message = "Logged out successfully." });
        }

        [HttpPost("logout-all")]
        [Authorize]
        public async Task<IActionResult> LogoutAll()
        {
            var userId = GetCurrentUserId();
            var count = await _authService.RevokeAllRefreshTokensAsync(userId, GetClientIp());
            return Ok(new
            {
                revokedSessions = count,
                message = "All active sessions revoked."
            });
        }

        // Initiates Google OAuth 2.0 redirect (pass ?role=Owner or ?role=Customer)
        [HttpGet("google-login")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public IActionResult GoogleLogin([FromQuery] UserRole role = UserRole.Customer)
        {
            var isGoogleConfigured = !string.IsNullOrWhiteSpace(_config["GoogleAuth:ClientId"])
                                  && !string.IsNullOrWhiteSpace(_config["GoogleAuth:ClientSecret"]);

            if (!isGoogleConfigured)
                return BadRequest(new { message = "Google OAuth is not configured on the server." });

            var safeRole = role == UserRole.Owner ? UserRole.Owner : UserRole.Customer;
            var props = new AuthenticationProperties
            {
                RedirectUri = Url.Action(nameof(GoogleCallback))
            };
            props.Items["role"] = safeRole.ToString();

            return Challenge(props, GoogleDefaults.AuthenticationScheme);
        }

        [HttpGet("google-callback")]
        [AllowAnonymous]
        public async Task<IActionResult> GoogleCallback()
        {
            var authResult = await HttpContext.AuthenticateAsync("ExternalCookie");
            if (!authResult.Succeeded || authResult.Principal == null)
                return Unauthorized(new { message = "Google authentication failed." });

            var googleId = authResult.Principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var email = authResult.Principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
            var fullName = authResult.Principal.FindFirstValue(ClaimTypes.Name) ?? email;
            var avatar = authResult.Principal.FindFirstValue("picture");

            var role = UserRole.Customer;
            if (authResult.Properties?.Items.TryGetValue("role", out var rawRole) == true &&
                Enum.TryParse<UserRole>(rawRole, out var parsedRole) &&
                parsedRole != UserRole.Admin)
            {
                role = parsedRole;
            }

            await HttpContext.SignOutAsync("ExternalCookie");

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(googleId))
                return BadRequest(new { message = "Google account did not return an email address." });

            var session = await _authService.LoginOrRegisterGoogleAsync(
                googleId, email, fullName, avatar, role, GetClientIp());

            var frontendBase = !string.IsNullOrWhiteSpace(_config["Frontend:BaseUrl"])
                ? _config["Frontend:BaseUrl"]!
                : _config.GetSection("Cors:AllowedOrigins")
                    .Get<string[]>()?
                    .FirstOrDefault(o => !string.IsNullOrWhiteSpace(o))
                ?? "http://localhost:5173";

            // Use URL fragment (#) so tokens are not sent in server access logs or Referer headers
            var redirectUrl =
                $"{frontendBase.Trim().TrimEnd('/')}/oauth-callback" +
                $"#token={Uri.EscapeDataString(session.Token)}" +
                $"&expiresAt={Uri.EscapeDataString(session.ExpiresAt.ToString("O"))}" +
                $"&refreshToken={Uri.EscapeDataString(session.RefreshToken)}" +
                $"&refreshTokenExpiresAt={Uri.EscapeDataString(session.RefreshTokenExpiresAt.ToString("O"))}";

            return Redirect(redirectUrl);
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<ActionResult<UserProfileDto>> GetMe()
        {
            var userId = GetCurrentUserId();
            return Ok(await _authService.GetProfileAsync(userId));
        }

        [HttpPut("profile")]
        [Authorize]
        public async Task<ActionResult<UserProfileDto>> UpdateProfile([FromBody] UpdateProfileDto dto)
        {
            var userId = GetCurrentUserId();
            return Ok(await _authService.UpdateProfileAsync(userId, dto));
        }

        [HttpPost("change-password")]
        [Authorize]
        [EnableRateLimiting("auth")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
        {
            var userId = GetCurrentUserId();
            await _authService.ChangePasswordAsync(userId, dto, GetClientIp());
            return Ok(new { message = "Password updated successfully. Active sessions have been revoked." });
        }

        private int GetCurrentUserId()
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(raw, out var id))
                throw new UnauthorizedAccessException("Invalid user token.");
            return id;
        }

        private string? GetClientIp() =>
            HttpContext.Connection.RemoteIpAddress?.ToString();
    }
}