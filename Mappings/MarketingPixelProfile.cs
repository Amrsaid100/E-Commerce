using AutoMapper;
using E_Commerce.Dtos.MarketingPixels;
using E_Commerce.Entities;

namespace E_Commerce.Mappings
{
    public class MarketingPixelProfile : Profile
    {
        public MarketingPixelProfile()
        {
            CreateMap<MarketingPixel, MarketingPixelDto>()
                .ForMember(d => d.Platform, o => o.MapFrom(s => s.Platform.ToString()));

            CreateMap<CreateMarketingPixelDto, MarketingPixel>()
                .ForMember(d => d.Platform, o => o.MapFrom(s => Enum.Parse<MarketingPlatform>(s.Platform, true)));

            CreateMap<UpdateMarketingPixelDto, MarketingPixel>()
                .ForMember(d => d.Platform, o => o.MapFrom(s => Enum.Parse<MarketingPlatform>(s.Platform, true)));
        }
    }
}