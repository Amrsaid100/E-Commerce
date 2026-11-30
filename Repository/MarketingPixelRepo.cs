using E_Commerce.DataContext;
using E_Commerce.Entities;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Repository
{
    public class MarketingPixelRepo : IMarketingPixelRepo
    {
        private readonly EcommerceDbContext _context;

        public MarketingPixelRepo(EcommerceDbContext context)
        {
            _context = context;
        }

        public async Task<List<MarketingPixel>> GetAllAsync()
        {
            return await _context.MarketingPixels
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<MarketingPixel>> GetActiveAsync()
        {
            return await _context.MarketingPixels
                .Where(x => x.IsActive)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();
        }

        public async Task<MarketingPixel?> GetByIdAsync(int id)
        {
            return await _context.MarketingPixels.FirstOrDefaultAsync(x => x.Id == id);
        }

        public async Task AddAsync(MarketingPixel pixel)
        {
            await _context.MarketingPixels.AddAsync(pixel);
        }

        public void Update(MarketingPixel pixel)
        {
            _context.MarketingPixels.Update(pixel);
        }

        public void Delete(MarketingPixel pixel)
        {
            _context.MarketingPixels.Remove(pixel);
        }
    }
}