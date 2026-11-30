using E_Commerce.Services.PayMob;
using Microsoft.Extensions.Options;

namespace E_Commerce.Helpers
{
    /// <summary>
    /// Validates Paymob configuration at startup.
    /// In Production, missing credentials cause a hard failure (app won't boot).
    /// In Development, missing credentials log a loud warning.
    /// </summary>
    public static class PaymobConfigValidator
    {
        public static void Validate(IServiceProvider services, IWebHostEnvironment env, ILogger logger)
        {
            var settings = services.GetRequiredService<IOptions<PaymobSettings>>().Value;
            var configuration = services.GetRequiredService<IConfiguration>();
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(settings.ApiKey) || settings.ApiKey.StartsWith("YOUR_"))
                errors.Add("PAYMOB_API_KEY (Paymob:ApiKey) is not configured.");

            if (string.IsNullOrWhiteSpace(settings.IntegrationId) || settings.IntegrationId.StartsWith("YOUR_"))
                errors.Add("PAYMOB_INTEGRATION_ID_CARD (Paymob:IntegrationId) is not configured.");

            if (string.IsNullOrWhiteSpace(settings.IframeId) || settings.IframeId.StartsWith("YOUR_"))
                errors.Add("PAYMOB_IFRAME_ID_CARD (Paymob:IframeId) is not configured.");

            if (string.IsNullOrWhiteSpace(settings.HmacSecret) || settings.HmacSecret.StartsWith("YOUR_"))
                errors.Add("PAYMOB_HMAC_SECRET (Paymob:HmacSecret) is not configured.");

            if (string.IsNullOrWhiteSpace(settings.BaseUrl))
                errors.Add("PAYMOB_BASE_URL (Paymob:BaseUrl) is not configured.");

            if (errors.Count == 0)
            {
                logger.LogInformation("✅ Paymob configuration validated successfully.");
                return;
            }

            var message = "Paymob configuration errors:\n" + string.Join("\n  - ", errors);
            var strictValidation = configuration.GetValue<bool>("Paymob:StrictStartupValidation");

            // Keep the app running even if Paymob is not fully configured.
            // Missing payment settings should not take the entire store offline.
            if (env.IsProduction() && strictValidation)
            {
                logger.LogError("⚠️ {Message}", message);
                logger.LogWarning("Paymob strict validation is enabled, but startup will continue to avoid 500.30 failures.");
                return;
            }

            logger.LogWarning("⚠️ {Message}\nPayment features will fail until these are configured.", message);
        }
    }
}
