using E_Commerce.Entities;

namespace E_Commerce.Repository
{
    public interface IMarketingPixelRepo
    {
        Task<List<MarketingPixel>> GetAllAsync();
        Task<List<MarketingPixel>> GetActiveAsync();
        Task<MarketingPixel?> GetByIdAsync(int id);
        Task AddAsync(MarketingPixel pixel);
        void Update(MarketingPixel pixel);
        void Delete(MarketingPixel pixel);
    }
}