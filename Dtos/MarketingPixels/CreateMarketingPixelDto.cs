namespace E_Commerce.Dtos.MarketingPixels
{
    public class CreateMarketingPixelDto
    {
        public string Name { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty;
        public string PixelId { get; set; } = string.Empty;
        public string? CustomScript { get; set; }
        public bool IsActive { get; set; } = true;
    }
}