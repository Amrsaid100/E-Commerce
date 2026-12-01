using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace E_Commerce.Services.FileStorage
{
    public class LocalFileStorageService : IFileStorageService
    {
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<LocalFileStorageService> _logger;

        // Allowed MIME types for image uploads
        private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "image/png",
            "image/jpeg",
            "image/jpg",
            "image/svg+xml",
            "image/webp",
            "image/jfif",
            "image/heic",
            "image/heif",
            "image/avif"
        };

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".png", ".jpg", ".jpeg", ".svg", ".webp", ".jfif", ".heic", ".heif", ".avif"
        };

        private const long MaxFileSizeBytes = 2 * 1024 * 1024; // 2 MB

        public LocalFileStorageService(IWebHostEnvironment env, ILogger<LocalFileStorageService> logger)
        {
            _env = env;
            _logger = logger;
        }

        public async Task<string> SaveFileAsync(IFormFile file, string subfolder)
        {
            if (file == null || file.Length == 0)
                throw new ArgumentException("File is empty.");

            if (file.Length > MaxFileSizeBytes)
                throw new ArgumentException($"File exceeds maximum allowed size of {MaxFileSizeBytes / (1024 * 1024)} MB.");

            var normalizedContentType = (file.ContentType ?? string.Empty)
                .Split(';', StringSplitOptions.RemoveEmptyEntries)[0]
                .Trim()
                .ToLowerInvariant();

            // Validate/normalize extension (mobile browsers sometimes send odd filenames)
            var ext = Path.GetExtension(file.FileName);
            if (!string.IsNullOrWhiteSpace(ext) && !AllowedExtensions.Contains(ext))
                throw new ArgumentException($"File extension '{ext}' is not allowed.");

            if (string.IsNullOrWhiteSpace(ext))
            {
                ext = normalizedContentType switch
                {
                    "image/png" => ".png",
                    "image/jpeg" => ".jpg",
                    "image/jpg" => ".jpg",
                    "image/svg+xml" => ".svg",
                    "image/webp" => ".webp",
                    "image/jfif" => ".jfif",
                    "image/heic" => ".heic",
                    "image/heif" => ".heif",
                    "image/avif" => ".avif",
                    _ => string.Empty
                };

                if (string.IsNullOrWhiteSpace(ext))
                    throw new ArgumentException($"File extension '{Path.GetExtension(file.FileName)}' is not allowed.");
            }

            // Validate MIME type after extension resolution. Some browsers may send empty/octet-stream.
            var mimeAllowed = !string.IsNullOrWhiteSpace(normalizedContentType) && AllowedMimeTypes.Contains(normalizedContentType);
            var genericMime = string.IsNullOrWhiteSpace(normalizedContentType) || normalizedContentType == "application/octet-stream";
            if (!mimeAllowed && !genericMime)
                throw new ArgumentException($"File type '{file.ContentType}' is not allowed. Allowed image types only.");

            // Build safe file name: sanitize and add unique suffix
            var safeName = SanitizeFileName(Path.GetFileNameWithoutExtension(file.FileName));
            var uniqueName = $"{safeName}_{Guid.NewGuid():N}{ext.ToLowerInvariant()}";

            // Ensure target directory exists
            var uploadsDir = Path.Combine(_env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "uploads", subfolder);
            Directory.CreateDirectory(uploadsDir);

            var filePath = Path.Combine(uploadsDir, uniqueName);

            // Block path traversal
            var fullTargetDir = Path.GetFullPath(uploadsDir);
            var fullFilePath = Path.GetFullPath(filePath);
            if (!fullFilePath.StartsWith(fullTargetDir, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Invalid file path detected.");

            await using var stream = new FileStream(filePath, FileMode.Create);
            await file.CopyToAsync(stream);

            _logger.LogInformation("File saved: {FilePath}", filePath);

            // Return public URL path
            return $"/uploads/{subfolder}/{uniqueName}";
        }

        public void DeleteFile(string? publicUrl)
        {
            if (string.IsNullOrWhiteSpace(publicUrl))
                return;

            try
            {
                // publicUrl looks like: /uploads/branding/logo_abc.png
                var relativePath = publicUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
                var fullPath = Path.Combine(_env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), relativePath);

                if (File.Exists(fullPath))
                {
                    File.Delete(fullPath);
                    _logger.LogInformation("File deleted: {FilePath}", fullPath);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete file: {Url}", publicUrl);
            }
        }

        /// <summary>
        /// Strips dangerous characters from file names.
        /// </summary>
        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return "file";

            // Remove path separators and other dangerous chars
            var invalid = Path.GetInvalidFileNameChars();
            var sanitized = new string(name.Where(c => !invalid.Contains(c) && c != '.' && c != ' ').ToArray());

            return string.IsNullOrWhiteSpace(sanitized) ? "file" : sanitized;
        }
    }
}
