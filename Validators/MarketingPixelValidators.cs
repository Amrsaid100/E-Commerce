using E_Commerce.Dtos.MarketingPixels;
using E_Commerce.Helpers;
using FluentValidation;
using E_Commerce.Entities;

namespace E_Commerce.Validators
{
    public class CreateMarketingPixelDtoValidator : AbstractValidator<CreateMarketingPixelDto>
    {
        public CreateMarketingPixelDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Name is required")
                .MaximumLength(100);

            RuleFor(x => x.Platform)
                .NotEmpty().WithMessage("Platform is required")
                .Must(p => Enum.TryParse<MarketingPlatform>(p, true, out _))
                .WithMessage("Invalid platform");

            RuleFor(x => x.PixelId)
                .NotEmpty().WithMessage("Pixel ID is required")
                .MaximumLength(128);

            RuleFor(x => x.CustomScript)
                .MaximumLength(8000)
                .Must(script => MarketingPixelScriptSanitizer.IsSafe(script))
                .WithMessage("Custom script contains unsafe content");
        }
    }

    public class UpdateMarketingPixelDtoValidator : AbstractValidator<UpdateMarketingPixelDto>
    {
        public UpdateMarketingPixelDtoValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Name is required")
                .MaximumLength(100);

            RuleFor(x => x.Platform)
                .NotEmpty().WithMessage("Platform is required")
                .Must(p => Enum.TryParse<MarketingPlatform>(p, true, out _))
                .WithMessage("Invalid platform");

            RuleFor(x => x.PixelId)
                .NotEmpty().WithMessage("Pixel ID is required")
                .MaximumLength(128);

            RuleFor(x => x.CustomScript)
                .MaximumLength(8000)
                .Must(script => MarketingPixelScriptSanitizer.IsSafe(script))
                .WithMessage("Custom script contains unsafe content");
        }
    }
}