using E_Commerce.Dtos.Settings;
using E_Commerce.Services.FileStorage;
using E_Commerce.Services.ShopSettingsService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Controllers
{
    [ApiController]
    [Route("api/settings")]
    public class SettingsController : ControllerBase
    {
        private readonly IShopSettingsService _settingsService;
        private readonly IFileStorageService _fileStorage;

        public SettingsController(IShopSettingsService settingsService, IFileStorageService fileStorage)
        {
            _settingsService = settingsService;
            _fileStorage = fileStorage;
        }

        // ───────────── GET /api/settings ─────────────
        // Public endpoint — returns branding + theme (used by storefront at boot)
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetSettings()
        {
            var dto = await _settingsService.GetSettingsAsync();
            return Ok(dto);
        }

        // ───────────── PUT /api/settings/branding ─────────────
        // Owner-only. Accepts multipart/form-data with optional logo & favicon files.
        [HttpPut("branding")]
        [Authorize(Roles = "Admin,Owner")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UpdateBranding(
            [FromForm] string? shopName,
            [FromForm] bool removeLogo,
            [FromForm] bool removeFavicon,
            IFormFile? logo,
            IFormFile? favicon)
        {
            try
            {
                string? logoUrl = null;
                string? faviconUrl = null;

                if (logo != null)
                {
                    try
                    {
                        logoUrl = await _fileStorage.SaveFileAsync(logo, "branding");
                    }
                    catch
                    {
                        logoUrl = await ToDataUrlAsync(logo);
                    }
                }

                if (favicon != null)
                {
                    try
                    {
                        faviconUrl = await _fileStorage.SaveFileAsync(favicon, "branding");
                    }
                    catch
                    {
                        faviconUrl = await ToDataUrlAsync(favicon);
                    }
                }

                var result = await _settingsService.UpdateBrandingAsync(shopName, logoUrl, faviconUrl, removeLogo, removeFavicon);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (DbUpdateException ex)
            {
                return BadRequest(new
                {
                    message = "Failed to persist branding settings. Please verify database schema is up-to-date and try again.",
                    details = ex.InnerException?.Message ?? ex.Message
                });
            }
        }

        private static async Task<string> ToDataUrlAsync(IFormFile file)
        {
            await using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            var bytes = ms.ToArray();
            var base64 = Convert.ToBase64String(bytes);

            var contentType = (file.ContentType ?? string.Empty)
                .Split(';', StringSplitOptions.RemoveEmptyEntries)[0]
                .Trim()
                .ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(contentType) || contentType == "application/octet-stream")
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                contentType = ext switch
                {
                    ".png" => "image/png",
                    ".jpg" => "image/jpeg",
                    ".jpeg" => "image/jpeg",
                    ".svg" => "image/svg+xml",
                    ".webp" => "image/webp",
                    ".ico" => "image/x-icon",
                    _ => "image/png"
                };
            }

            return $"data:{contentType};base64,{base64}";
        }

        // ───────────── PUT /api/settings/theme ─────────────
        // Owner-only. JSON body with color/font/radius/headerVariant fields.
        [HttpPut("theme")]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> UpdateTheme([FromBody] UpdateThemeDto dto)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return BadRequest(new { message = "Validation failed", errors });
            }

            try
            {
                var result = await _settingsService.UpdateThemeAsync(dto);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ───────────── PUT /api/settings/footer ─────────────
        // Owner-only. JSON body with footer fields.
        [HttpPut("footer")]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> UpdateFooter([FromBody] UpdateFooterDto dto)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return BadRequest(new { message = "Validation failed", errors });
            }

            try
            {
                var result = await _settingsService.UpdateFooterAsync(dto);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
