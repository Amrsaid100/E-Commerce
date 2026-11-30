using AutoMapper;
using E_Commerce.Dtos.MarketingPixels;
using E_Commerce.DataContext;
using E_Commerce.Entities;
using E_Commerce.Helpers;
using E_Commerce.Repository;

namespace E_Commerce.Services.MarketingPixels
{
    public class MarketingPixelService : IMarketingPixelService
    {
        private readonly IMarketingPixelRepo _repo;
        private readonly IMapper _mapper;
        private readonly EcommerceDbContext _db;

        public MarketingPixelService(IMarketingPixelRepo repo, IMapper mapper, EcommerceDbContext db)
        {
            _repo = repo;
            _mapper = mapper;
            _db = db;
        }

        public async Task<List<MarketingPixelDto>> GetAllAsync()
        {
            var pixels = await _repo.GetAllAsync();
            return _mapper.Map<List<MarketingPixelDto>>(pixels);
        }

        public async Task<List<MarketingPixelDto>> GetActiveAsync()
        {
            var pixels = await _repo.GetActiveAsync();
            return _mapper.Map<List<MarketingPixelDto>>(pixels);
        }

        public async Task<MarketingPixelDto?> GetByIdAsync(int id)
        {
            var pixel = await _repo.GetByIdAsync(id);
            return pixel == null ? null : _mapper.Map<MarketingPixelDto>(pixel);
        }

        public async Task<MarketingPixelDto> CreateAsync(CreateMarketingPixelDto dto)
        {
            Validate(dto.Platform, dto.PixelId, dto.CustomScript);

            var entity = new MarketingPixel
            {
                Name = dto.Name.Trim(),
                Platform = Enum.Parse<MarketingPlatform>(dto.Platform, true),
                PixelId = dto.PixelId.Trim(),
                CustomScript = MarketingPixelScriptSanitizer.Sanitize(dto.CustomScript),
                IsActive = dto.IsActive
            };

            await _repo.AddAsync(entity);
            await _db.SaveChangesAsync();
            return _mapper.Map<MarketingPixelDto>(entity);
        }

        public async Task<MarketingPixelDto?> UpdateAsync(int id, UpdateMarketingPixelDto dto)
        {
            var entity = await _repo.GetByIdAsync(id);
            if (entity == null) return null;

            Validate(dto.Platform, dto.PixelId, dto.CustomScript);

            entity.Name = dto.Name.Trim();
            entity.Platform = Enum.Parse<MarketingPlatform>(dto.Platform, true);
            entity.PixelId = dto.PixelId.Trim();
            entity.CustomScript = MarketingPixelScriptSanitizer.Sanitize(dto.CustomScript);
            entity.IsActive = dto.IsActive;

            _repo.Update(entity);
            await _db.SaveChangesAsync();
            return _mapper.Map<MarketingPixelDto>(entity);
        }

        public async Task<bool> ToggleStatusAsync(int id)
        {
            var entity = await _repo.GetByIdAsync(id);
            if (entity == null) return false;

            entity.IsActive = !entity.IsActive;
            _repo.Update(entity);
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var entity = await _repo.GetByIdAsync(id);
            if (entity == null) return false;

            _repo.Delete(entity);
            await _db.SaveChangesAsync();
            return true;
        }

        private static void Validate(string platform, string pixelId, string? customScript)
        {
            if (!Enum.TryParse<MarketingPlatform>(platform, true, out _))
                throw new InvalidOperationException("Invalid pixel platform.");

            if (!MarketingPixelScriptSanitizer.IsValidPixelId(platform, pixelId))
                throw new InvalidOperationException("Invalid pixel ID for the selected platform.");

            _ = MarketingPixelScriptSanitizer.Sanitize(customScript);
        }
    }
}