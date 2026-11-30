using E_Commerce.Dtos.MarketingPixels;

namespace E_Commerce.Services.MarketingPixels
{
    public interface IMarketingPixelService
    {
        Task<List<MarketingPixelDto>> GetAllAsync();
        Task<List<MarketingPixelDto>> GetActiveAsync();
        Task<MarketingPixelDto?> GetByIdAsync(int id);
        Task<MarketingPixelDto> CreateAsync(CreateMarketingPixelDto dto);
        Task<MarketingPixelDto?> UpdateAsync(int id, UpdateMarketingPixelDto dto);
        Task<bool> ToggleStatusAsync(int id);
        Task<bool> DeleteAsync(int id);
    }
}