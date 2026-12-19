using ParkWala.API.Helpers;

namespace ParkWala.API.Services
{
    public interface IFileStorageService
    {
        Task<string> SaveParkingSpaceImageAsync(IFormFile file);
        Task<string> SavePrivateCnicDocumentAsync(IFormFile file);
        (Stream Stream, string ContentType)? OpenPrivateCnicFile(string fileName);
        bool DeleteParkingSpaceImage(string? relativeUrl);
    }

    public class FileStorageService : IFileStorageService
    {
        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB
        private static readonly HashSet<string> ImageExtensions = [".jpg", ".jpeg", ".png", ".webp"];
        private static readonly HashSet<string> DocumentExtensions = [".jpg", ".jpeg", ".png", ".webp", ".pdf"];

        private readonly string _spacesFolder;
        private readonly string _cnicFolder;

        public FileStorageService(IWebHostEnvironment env)
        {
            var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
            _spacesFolder = Path.GetFullPath(Path.Combine(webRoot, "uploads", "spaces"));
            _cnicFolder = Path.GetFullPath(Path.Combine(env.ContentRootPath, "App_Data", "uploads", "cnic"));

            Directory.CreateDirectory(_spacesFolder);
            Directory.CreateDirectory(_cnicFolder);
        }

        public async Task<string> SaveParkingSpaceImageAsync(IFormFile file)
        {
            var ext = ValidateFile(file, ImageExtensions);
            var fileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(_spacesFolder, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            return $"/uploads/spaces/{fileName}";
        }

        public async Task<string> SavePrivateCnicDocumentAsync(IFormFile file)
        {
            var ext = ValidateFile(file, DocumentExtensions);
            var fileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(_cnicFolder, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            // Returns only the opaque filename; fetched via Admin-only /api/uploads/cnic/{fileName}
            return fileName;
        }

        public (Stream Stream, string ContentType)? OpenPrivateCnicFile(string fileName)
        {
            var safeName = Path.GetFileName(fileName);
            if (string.IsNullOrWhiteSpace(safeName) || safeName != fileName)
                return null;

            var fullPath = Path.GetFullPath(Path.Combine(_cnicFolder, safeName));
            if (!IsInsideDirectory(fullPath, _cnicFolder) || !File.Exists(fullPath))
                return null;

            var ext = Path.GetExtension(safeName).ToLowerInvariant();
            var contentType = ext switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "image/jpeg"
            };

            return (new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read), contentType);
        }

        public bool DeleteParkingSpaceImage(string? relativeUrl)
        {
            if (string.IsNullOrWhiteSpace(relativeUrl)) return false;

            var safeName = Path.GetFileName(relativeUrl);
            if (string.IsNullOrWhiteSpace(safeName)) return false;

            var fullPath = Path.GetFullPath(Path.Combine(_spacesFolder, safeName));
            if (!IsInsideDirectory(fullPath, _spacesFolder) || !File.Exists(fullPath))
                return false;

            File.Delete(fullPath);
            return true;
        }

        private static string ValidateFile(IFormFile file, HashSet<string> allowedExtensions)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("Uploaded file is empty.");

            if (file.Length > MaxFileSizeBytes)
                throw new ArgumentException("File exceeds the 5 MB limit.");

            if (string.IsNullOrWhiteSpace(file.FileName))
                throw new ArgumentException("Uploaded file must have a valid filename.");

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
                throw new ArgumentException($"Unsupported file type '{ext}'. Allowed: {string.Join(", ", allowedExtensions)}.");

            if (!InputSanitizer.HasValidFileSignature(file, ext))
                throw new ArgumentException($"File contents do not match the '{ext}' format.");

            return ext;
        }

        private static bool IsInsideDirectory(string candidateFullPath, string directoryFullPath)
        {
            var normalizedDir = directoryFullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                                + Path.DirectorySeparatorChar;
            var comparison = OperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            return candidateFullPath.StartsWith(normalizedDir, comparison);
        }
    }
}