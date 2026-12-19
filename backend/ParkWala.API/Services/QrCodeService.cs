using System.Security.Cryptography;
using System.Text;
using ParkWala.API.Models;
using QRCoder;

namespace ParkWala.API.Services
{
    public interface IQrCodeService
    {
        string GenerateCheckInToken(Booking booking);
        bool TryParseAndVerifyToken(string token, out int bookingId, out int parkingSpaceId);
        byte[] RenderPng(string payload, int pixelsPerModule = 10);
    }

    public class QrCodeService : IQrCodeService
    {
        private readonly byte[] _signingKey;

        public QrCodeService(IConfiguration config)
        {
            var rawKey = config["Qr:SigningKey"] ?? config["Jwt:Key"];
            if (string.IsNullOrWhiteSpace(rawKey))
                throw new InvalidOperationException("Set Jwt:Key (or Qr:SigningKey) in user-secrets/env to sign QR codes.");

            _signingKey = Encoding.UTF8.GetBytes(rawKey);
        }

        public string GenerateCheckInToken(Booking booking)
        {
            var data = $"PW1.{booking.Id}.{booking.ParkingSpaceId}.{booking.CustomerId}";
            var sig = ComputeSignature(data);
            return $"{data}.{sig}";
        }

        public bool TryParseAndVerifyToken(string token, out int bookingId, out int parkingSpaceId)
        {
            bookingId = 0;
            parkingSpaceId = 0;

            if (string.IsNullOrWhiteSpace(token)) return false;
            var parts = token.Trim().Split('.');
            if (parts.Length != 5 || parts[0] != "PW1") return false;

            if (!int.TryParse(parts[1], out bookingId) ||
                !int.TryParse(parts[2], out parkingSpaceId) ||
                !int.TryParse(parts[3], out _))
            {
                return false;
            }

            var data = $"{parts[0]}.{parts[1]}.{parts[2]}.{parts[3]}";
            var expectedSig = Encoding.UTF8.GetBytes(ComputeSignature(data));
            var actualSig = Encoding.UTF8.GetBytes(parts[4]);

            return expectedSig.Length == actualSig.Length &&
                   CryptographicOperations.FixedTimeEquals(expectedSig, actualSig);
        }

        public byte[] RenderPng(string payload, int pixelsPerModule = 10)
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);
            using var png = new PngByteQRCode(data);
            return png.GetGraphic(pixelsPerModule);
        }

        private string ComputeSignature(string data)
        {
            using var hmac = new HMACSHA256(_signingKey);
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
            // URL-safe Base64 trimmed to 24 chars for compact QR scanning
            return Convert.ToBase64String(hash)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=')[..24];
        }
    }
}