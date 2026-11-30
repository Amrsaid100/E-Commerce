using E_Commerce.DataContext;
using E_Commerce.Helpers;
using E_Commerce.Middleware;
using E_Commerce.Repositories.CategoryRepository;
using E_Commerce.Repository;
using E_Commerce.Services.Authservice;
using E_Commerce.Dtos.Payment;
using E_Commerce.Services.CartService;
using E_Commerce.Services.CategoryService;
using E_Commerce.Services.EmailService;
using E_Commerce.Services.JwtServices;
using E_Commerce.Services.PayMob;
using E_Commerce.Entities;
using E_Commerce.Services.FileStorage;
using E_Commerce.Services.ProductService;
using E_Commerce.Services.MarketingPixels;
using E_Commerce.Services.ShopSettingsService;
using E_Commerce.UnitOfWork;
using E_Commerce.Mappings;
using AutoMapper;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Diagnostics.Metrics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.ResponseCompression;
namespace E_Commerce
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Controllers
            builder.Services.AddControllers().AddJsonOptions(options => {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });

            // FluentValidation
            builder.Services.AddFluentValidationAutoValidation();
            builder.Services.AddValidatorsFromAssemblyContaining<Program>();

            // Swagger
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();

            // AutoMapper
            builder.Services.AddAutoMapper(typeof(MarketingPixelProfile));

            // DbContext
            builder.Services.AddDbContext<EcommerceDbContext>(options =>
            {
                options.UseSqlServer(
      builder.Configuration.GetConnectionString("EcommerceConnectionString"),
      sqlOptions =>
      {
          sqlOptions.CommandTimeout(180);
          sqlOptions.EnableRetryOnFailure(
              maxRetryCount: 5,
              maxRetryDelay: TimeSpan.FromSeconds(10),
              errorNumbersToAdd: null);
      }
  );
            });

            // Repositories
            builder.Services.AddScoped(typeof(IGenericRepo<>), typeof(GenericRepo<>));
            builder.Services.AddScoped<IProductRepo, ProductRepo>();
            builder.Services.AddScoped<ICartRepo, CartRepo>();
            builder.Services.AddScoped<IUserRepo, UserRepo>();
            builder.Services.AddScoped<IRefreshTokenRepo, RefreshTokenRepo>();
            builder.Services.AddScoped<IRevokedTokenRepo, RevokedTokenRepo>();
            builder.Services.AddScoped<IOrderRepo, OrderRepo>();
            builder.Services.AddScoped<ICategoryRepo, CategoryRepo>();


            // Unit of Work
            builder.Services.AddScoped<IUnitOfWork, UnitOfWork.UnitOfWork>();

            // Services
            builder.Services.AddSingleton<IJwtService, E_Commerce.Services.JwtServices.JwtService>();
            builder.Services.AddScoped<IEmailService, EmailService>();
            builder.Services.AddScoped<IAuthService, E_Commerce.Services.Authservice.AuthService>();
            builder.Services.AddScoped<IProductService, ProdService>();
            builder.Services.AddScoped<ICartService, CartServices>();
            builder.Services.AddScoped<ICategoryService, CategoryService>();
            builder.Services.AddScoped<IMarketingPixelRepo, MarketingPixelRepo>();
            builder.Services.AddScoped<IMarketingPixelService, MarketingPixelService>();

            // Shop settings & file storage
            builder.Services.AddScoped<IShopSettingsService, ShopSettingsService>();
            builder.Services.AddScoped<IFileStorageService, LocalFileStorageService>();

            // Response Caching and Compression for Performance
            builder.Services.AddResponseCaching(options =>
            {
                options.MaximumBodySize = 1024 * 1024; // 1 MB
                options.UseCaseSensitivePaths = false;
            });

            builder.Services.AddResponseCompression(options =>
            {
                options.Providers.Add<BrotliCompressionProvider>();
                options.Providers.Add<GzipCompressionProvider>();
                options.MimeTypes = new[]
                {
                    "application/json",
                    "application/javascript",
                    "text/javascript",
                    "text/plain",
                    "text/html",
                    "text/css",
                    "text/xml"
                };
            });

            // In-memory cache for frequently accessed data
            builder.Services.AddMemoryCache(options =>
            {
                options.CompactionPercentage = 0.25;
                options.SizeLimit = 100 * 1024 * 1024; // 100 MB max cache size
            });

            var paymobEnabled = builder.Configuration.GetValue<bool>("Paymob:Enabled");

            // Paymob payment services
            // Always register a safe fallback so controllers never fail DI activation.
            builder.Services.AddScoped<IPaymobPaymentService, global::E_Commerce.Services.PayMob.DisabledPaymobPaymentService>();

            if (paymobEnabled)
            {
                builder.Services.Configure<PaymobSettings>(builder.Configuration.GetSection("Paymob"));
                builder.Services.AddHttpClient<IPaymobClient, PaymobClient>();
                builder.Services.AddScoped<IPaymobPaymentService, global::E_Commerce.Services.PayMob.PaymobPaymentService>();
                builder.Services.AddHostedService<PaymentTimeoutService>();
            }
            // JWT Authentication
            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
         var issuer = builder.Configuration["Jwt:Issuer"];
         var audience = builder.Configuration["Jwt:Audience"];
         var key = builder.Configuration["Jwt:Key"];

         options.TokenValidationParameters = new TokenValidationParameters
         {
             ValidateIssuer = true, 
             ValidateAudience = true,
             ValidateLifetime = true,
             ValidateIssuerSigningKey = true,
             RequireExpirationTime = true,
             ClockSkew = TimeSpan.FromMinutes(2),

             ValidIssuer = issuer,
             ValidAudience = audience,
             IssuerSigningKey = new SymmetricSecurityKey(
                 Encoding.UTF8.GetBytes(key!)
             )
         };

                    //  IMPORTANT: check revoked jti on every request
                    options.Events = new JwtBearerEvents
                    {
                        OnAuthenticationFailed = context =>
                        {
                            Console.WriteLine($"❌ Auth Failed: {context.Exception.Message}");
                            return Task.CompletedTask;
                        },
                        OnTokenValidated = async context =>
                        {
                            Console.WriteLine($"✅ Token Validated - User: {context.Principal?.Identity?.Name}");

                            var db = context.HttpContext.RequestServices
                                .GetRequiredService<EcommerceDbContext>();

                            var jti = context.Principal?
                                .FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)
                                ?.Value;

                            Console.WriteLine($"🔍 Checking JTI: {jti}");

                            if (!string.IsNullOrEmpty(jti))
                            {
                                var revoked = await db.RevokedTokens
                                    .AnyAsync(x => x.Jti == jti && x.ExpiresAtUtc > DateTime.UtcNow);

                                Console.WriteLine($"🔍 Token revoked? {revoked}");

                                if (revoked)
                                {
                                    Console.WriteLine($"❌ Token is REVOKED!");
                                    context.Fail("Token revoked");
                                }
                            }
                        }
                    };
                });

            builder.Services.AddAuthorization();

            // CORS
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAngular", policy => {
                    policy.AllowAnyOrigin()  // Allow all origins for development
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
            });

            // Rate Limiting
            builder.Services.AddRateLimiter(options =>
            {
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: context.Request.Headers["Authorization"].ToString() ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",

                        factory: partition => new FixedWindowRateLimiterOptions
                        {
                            AutoReplenishment = true,
                            PermitLimit = 100,
                            Window = TimeSpan.FromMinutes(1)
                        }));

                options.OnRejected = async (context, token) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    await context.HttpContext.Response.WriteAsJsonAsync(new { message = "Too many requests. Please try again later." }, cancellationToken: token);
                };
            });

            var app = builder.Build();

            // Validate Paymob configuration only when enabled
            if (paymobEnabled)
            {
                PaymobConfigValidator.Validate(
                    app.Services,
                    app.Environment,
                    app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("PaymobConfigValidator"));
            }
            else
            {
                app.Services.GetRequiredService<ILoggerFactory>()
                    .CreateLogger("PaymobConfigValidator")
                    .LogWarning("Paymob integration is disabled (Paymob:Enabled=false).");
            }

            // IMPORTANT:
            // Do not block application startup with database migration/seeding in production.
            // On IIS/App Service, long SQL retries can trigger HTTP 500.30 before the app finishes booting.
            // Run migrations manually during deployment instead.
            if (app.Environment.IsDevelopment() || builder.Configuration.GetValue<bool>("Database:RunMigrationsOnStartup"))
            {
                using (var scope = app.Services.CreateScope())
                {
                    var db = scope.ServiceProvider.GetRequiredService<EcommerceDbContext>();
                    try
                    {
                        Console.WriteLine(" Ensuring database is migrated...");
                        db.Database.Migrate();
                        Console.WriteLine(" Database ready");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($" Migration failed: {ex.Message}");
                    }
                }

                try
                {
                    await DbSeeder.SeedOwnerAsync(app);
                }
                catch (Exception ex)
                {
                    // Don't crash the whole app if DB is misconfigured/unavailable
                    Console.WriteLine($"❌ Seeding owner failed: {ex.Message}");
                }
            }
            else
            {
                Console.WriteLine(" Startup DB migration/seeding skipped. Run migrations manually during deployment.");
            }

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // Static files (wwwroot - add product form, etc.)
            app.UseDefaultFiles();
            app.UseStaticFiles(new StaticFileOptions
            {
                OnPrepareResponse = ctx =>
                {
                    // Cache static files for 30 days
                    ctx.Context.Response.Headers.CacheControl = "public, max-age=2592000, immutable";
                }
            });

            // Response Compression Middleware (must be early in pipeline)
            app.UseResponseCompression();

            // Response Caching Middleware
            app.UseResponseCaching();

            // Middleware Pipeline
            app.UseMiddleware<RequestResponseLoggingMiddleware>();
            app.UseMiddleware<GlobalExceptionMiddleware>();

            // CORS must be before Auth
            app.UseCors("AllowAngular");

            // Temporarily disable Rate Limiter for debugging
            // app.UseRateLimiter();

            // Important: Authentication Before Authorization
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();
            app.MapFallbackToFile("index.html");
            app.Run();
        }
    }
}

namespace E_Commerce.Services.PayMob
{
    public class DisabledPaymobPaymentService : IPaymobPaymentService
    {
        private static InvalidOperationException DisabledException()
            => new("Paymob payment is disabled. Set Paymob:Enabled=true and configure Paymob settings to use online payment.");

        public Task<PaymobSessionResponseDto> CreateSessionAsync(int orderId, int userId, string? idempotencyKey)
            => throw DisabledException();

        public Task<PaymentStatusDto> GetPaymentStatusAsync(int paymentId, int userId)
            => throw DisabledException();

        public Task ProcessWebhookAsync(PaymobTransactionObj transaction)
            => throw DisabledException();

        public Task<RefundResponseDto> RefundAsync(int paymentId, long? amountCents, string? reason)
            => throw DisabledException();

        public Task<PaymobSessionResponseDto> RetryPaymentAsync(int paymentId, int userId)
            => throw DisabledException();
    }
}