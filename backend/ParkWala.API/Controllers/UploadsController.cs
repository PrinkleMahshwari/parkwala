using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using ParkWala.API.Services;

namespace ParkWala.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UploadsController : ControllerBase
    {
        private const long MaxUploadRequestBytes = 6 * 1024 * 1024; // 5 MB file + multipart overhead
        private readonly IFileStorageService _storage;

        public UploadsController(IFileStorageService storage) => _storage = storage;

        [HttpPost("space-image")]
        [Authorize(Roles = "Owner,Admin")]
        [EnableRateLimiting("uploads")]
        [RequestSizeLimit(MaxUploadRequestBytes)]
        public async Task<IActionResult> UploadSpaceImage(IFormFile file)
        {
            var url = await _storage.SaveParkingSpaceImageAsync(file);
            return Ok(new { url });
        }

        [HttpPost("cnic")]
        [Authorize(Roles = "Owner,Admin")]
        [EnableRateLimiting("uploads")]
        [RequestSizeLimit(MaxUploadRequestBytes)]
        public async Task<IActionResult> UploadCnic(IFormFile file)
        {
            var fileName = await _storage.SavePrivateCnicDocumentAsync(file);
            return Ok(new { fileName, message = "CNIC stored securely outside wwwroot." });
        }

        [HttpGet("cnic/{fileName}")]
        [Authorize(Roles = "Admin")]
        public IActionResult ViewPrivateCnic(string fileName)
        {
            var result = _storage.OpenPrivateCnicFile(fileName);
            if (result == null) return NotFound(new { message = "Document not found." });

            Response.Headers.CacheControl = "no-store";
            return File(result.Value.Stream, result.Value.ContentType);
        }
    }
}