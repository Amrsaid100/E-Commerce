using System.ComponentModel.DataAnnotations;

namespace E_Commerce.Entities
{
    public enum MarketingPlatform
    {
        Meta = 1,
        TikTok = 2,
        Google = 3,
        Snapchat = 4,
        LinkedIn = 5
    }

    public class MarketingPixel
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public MarketingPlatform Platform { get; set; }

        [Required, MaxLength(128)]
        public string PixelId { get; set; } = string.Empty;

        [MaxLength(8000)]
        public string? CustomScript { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Egypt Standard Time");
    }
}