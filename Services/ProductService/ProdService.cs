using E_Commerce.DataContext;
using E_Commerce.Dtos.Helpers;
using E_Commerce.Dtos.ProductDtos;
using E_Commerce.Entities;
using E_Commerce.UnitOfWork;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;

namespace E_Commerce.Services.ProductService
{
    public class ProdService : IProductService
    {
        private readonly IUnitOfWork work;
        private readonly IWebHostEnvironment _env;
        private readonly EcommerceDbContext _context;

        public ProdService(IUnitOfWork unitOfWork, IWebHostEnvironment env, EcommerceDbContext context)
        {
            work = unitOfWork;
            _env = env;
            _context = context;
        }

        public async Task<ProductDto> AddProductAsync(NewProductDto productDto)
        {
            if (productDto == null)
                throw new ArgumentNullException(nameof(productDto));

            // Auto-create default variant if none provided
            if (productDto.Variants == null || !productDto.Variants.Any())
            {
                productDto.Variants = new List<NewProductVariantDto>
                {
                    new NewProductVariantDto
                    {
                        Price = productDto.Price,
                        Quantity = 100,
                        Color = "Default",
                        Size = "One Size"
                    }
                };
            }

            if (string.IsNullOrWhiteSpace(productDto.CategoryName))
                throw new ArgumentException("CategoryName is required.", nameof(productDto));

            // Validate field lengths to match entity constraints
            if (string.IsNullOrWhiteSpace(productDto.Name))
                throw new ArgumentException("Product name is required.", nameof(productDto));

            if (productDto.Name.Length > 300)
                throw new ArgumentException("Product name must be 300 characters or less.", nameof(productDto));

            if (string.IsNullOrWhiteSpace(productDto.Description))
                throw new ArgumentException("Product description is required.", nameof(productDto));

            if (productDto.Description.Length > 200)
                throw new ArgumentException("Product description must be 200 characters or less.", nameof(productDto));

            // Resolve category by name and ensure CategoryId is set
            var category = await work.Categories.GetByNameAsync(productDto.CategoryName);
            if (category == null)
            {
                category = new Category { 
                    Name = productDto.CategoryName,
                    Description = $"Auto-generated category for {productDto.CategoryName}"
                };
                await work.Categories.AddAsync(category);
                await work.SaveChangesAsync();
            }

            // Create product first - WITHOUT any related entities
            var product = new Product
            {
                Name = productDto.Name,
                Description = productDto.Description,
                CategoryId = category.Id,
                Price = productDto.Price,
                IsOnSale = productDto.IsOnSale,
                SalePrice = productDto.SalePrice,
                ShippingCost = productDto.ShippingCost
            };

            await work.Products.AddAsync(product);
            await work.SaveChangesAsync();

            // Prepare all images first (indexed from upload)
            var allImages = new List<ProductImage>();
            if (productDto.Images != null && productDto.Images.Any())
            {
                foreach (var img in productDto.Images)
                {
                    var normalizedImage = await NormalizeIncomingImageAsync(img.ImageData);
                    if (string.IsNullOrWhiteSpace(normalizedImage))
                        continue;
                    allImages.Add(new ProductImage
                    {
                        ProductId = product.Id,
                        ImageUrl = normalizedImage,
                        VariantId = null // Will be set when assigning to variant
                    });
                }
            }

            // Now add variants separately and assign images based on ImageIndices
            if (productDto.Variants != null && productDto.Variants.Any())
            {
                var variantIndex = 0;
                foreach (var v in productDto.Variants)
                {
                    var variant = new ProductVariant
                    {
                        ProductId = product.Id,
                        Price = v.Price,
                        Quantity = v.Quantity,
                        Color = v.Color ?? "Default",
                        Size = v.Size ?? "One Size"
                    };
                    await work.ProductVariants.AddAsync(variant);
                    await work.SaveChangesAsync(); // Save to get variant ID

                    // Assign images to this variant based on ImageIndices
                    if (v.ImageIndices != null && v.ImageIndices.Any())
                    {
                        foreach (var imgIdx in v.ImageIndices)
                        {
                            if (imgIdx >= 0 && imgIdx < allImages.Count)
                            {
                                allImages[imgIdx].VariantId = variant.Id;
                            }
                        }
                    }

                    variantIndex++;
                }
            }

            // Add all images to database
            foreach (var img in allImages)
            {
                await work.ProductImages.AddAsync(img);
            }
            await work.SaveChangesAsync();

            // Reload product with all relationships
            var savedProduct = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Variants)
                .Include(p => p.Images)
                .FirstOrDefaultAsync(p => p.Id == product.Id);

            return MapToDto(savedProduct!);
        }

        public async Task<List<ProductDto>> GetAllProductByCategoryNameAsync(string categoryName)
        {
            if (string.IsNullOrWhiteSpace(categoryName))
                return new List<ProductDto>();

            var products = await work.Products.GetProductsByCategoryAsync(categoryName);

            if (products == null || !products.Any())
                return new List<ProductDto>();

            return products.Select(MapToDto).ToList();
        }

        public async Task<List<ProductDto>> GetAllProductsAsync(bool includeDeleted = false)
        {
            if (!includeDeleted)
            {
                var products = await work.Products.GetAllWithIncludesAsync();
                if (products == null || !products.Any())
                    return new List<ProductDto>();

                return products.Select(MapToDto).ToList();
            }

            // Admin requested including deleted products: bypass global filters
            var productsWithDeleted = await _context.Products
                .IgnoreQueryFilters()
                .Include(p => p.Variants)
                .Include(p => p.Images)
                .Include(p => p.Category)
                .ToListAsync();

            if (productsWithDeleted == null || !productsWithDeleted.Any())
                return new List<ProductDto>();

            return productsWithDeleted.Select(MapToDto).ToList();
        }

        public async Task<ProductDto?> GetProductBySearchAsync(string search)
        {
            if (string.IsNullOrWhiteSpace(search))
                return null;

            var product = await work.Products.GetProductBySearchAsync(search);
            if (product == null)
                return null;

            return MapToDto(product);
        }

        public async Task<ProductDto?> GetProductByIdAsync(int productId)
        {
            var product = await work.Products.GetByIdAsync(productId);
            if (product == null)
                return null;

            return MapToDto(product);
        }

        public async Task<bool> RemoveProductAsync(int productId)
        {
            // Use the DbContext directly to ensure we get a tracked entity
            var product = await _context.Products.FindAsync(productId);
            if (product == null)
                return false;

            // Soft-delete: mark as deleted instead of hard removing so orders and history remain intact
            product.IsDeleted = true;
            product.DeletedAt = DateTime.UtcNow;

            // Persist changes via UnitOfWork save (keeps behavior consistent)
            await work.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateProductAsync(int productId, ProductDto newProduct)
        {
            if (newProduct == null)
                throw new ArgumentNullException(nameof(newProduct));

            var product = await work.Products.GetByIdAsync(productId);
            if (product == null)
                return false;

            product.Name = newProduct.Name;
            product.Description = newProduct.Description;
            product.Price = newProduct.Price;
            product.IsOnSale = newProduct.IsOnSale;
            product.SalePrice = newProduct.SalePrice;

            // Update category if CategoryName provided
            if (!string.IsNullOrWhiteSpace(newProduct.CategoryName))
            {
                var category = await work.Categories.GetByNameAsync(newProduct.CategoryName);
                if (category == null)
                {
                    category = new Category { 
                        Name = newProduct.CategoryName,
                        Description = $"Auto-generated category for {newProduct.CategoryName}"
                    };
                    await work.Categories.AddAsync(category);
                    await work.SaveChangesAsync();
                }
                product.CategoryId = category.Id;
                product.Category = category;
            }

            // Replace Variants - IMPORTANT: Clear and recreate to avoid adding duplicates
            var createdVariants = new List<ProductVariant>();
            if (newProduct.Variants != null && newProduct.Variants.Any())
            {
                // Remove existing variants from database to avoid duplicates
                if (product.Variants != null && product.Variants.Any())
                {
                    var existingVariants = product.Variants.ToList();
                    foreach (var oldVariant in existingVariants)
                    {
                        await work.ProductVariants.DeleteAsync(oldVariant);
                    }
                    await work.SaveChangesAsync();
                }

                product.Variants = new List<ProductVariant>();

                foreach (var v in newProduct.Variants)
                {
                    // Create new variant - stock is SET to the new value, not added
                    var newVariant = new ProductVariant
                    {
                        ProductId = product.Id,
                        Price = v.Price,
                        Quantity = v.Quantity, // This SETS the quantity to the new value
                        Color = v.Color ?? "Default",
                        Size = v.Size ?? "One Size"
                    };
                    product.Variants.Add(newVariant);
                    createdVariants.Add(newVariant);
                }
            }

            // Replace Images ONLY if new images are explicitly provided
            // If Images property is null or empty, keep existing images unchanged
            if (newProduct.Images != null && newProduct.Images.Any())
            {
                // Clear existing images (EF will handle cascade delete)
                if (product.Images != null && product.Images.Any())
                {
                    product.Images.Clear();
                }
                else
                {
                    product.Images = new List<ProductImage>();
                }

                for (var imgIndex = 0; imgIndex < newProduct.Images.Count; imgIndex++)
                {
                    var img = newProduct.Images[imgIndex];
                    var imageUrl = await NormalizeIncomingImageAsync(img.ImageData);
                    if (string.IsNullOrWhiteSpace(imageUrl))
                        continue;

                    ProductVariant? matchedVariant = null;
                    if (newProduct.Variants != null && newProduct.Variants.Any() && createdVariants.Any())
                    {
                        for (var variantIndex = 0; variantIndex < newProduct.Variants.Count && variantIndex < createdVariants.Count; variantIndex++)
                        {
                            var indices = newProduct.Variants[variantIndex].ImageIndices;
                            if (indices != null && indices.Contains(imgIndex))
                            {
                                matchedVariant = createdVariants[variantIndex];
                                break;
                            }
                        }
                    }

                    var newImage = new ProductImage
                    {
                        ProductId = product.Id,
                        ImageUrl = imageUrl,
                        ProductVariant = matchedVariant
                    };
                    product.Images.Add(newImage);
                }
            }

            await work.SaveChangesAsync();
            return true;
        }

        public async Task<PagedResult<ProductDto>> GetPagedProductsAsync(
            PaginationParams paginationParams,
            string? categoryName = null,
            string? search = null)
        {
            var (products, totalCount) = await work.Products.GetPagedProductsAsync(paginationParams, categoryName, search);

            var productDtos = products.Select(MapToDto).ToList();

            return new PagedResult<ProductDto>(
                paginationParams.PageNumber,
                paginationParams.PageSize,
                totalCount,
                productDtos
            );
        }

        // Mapping
        private ProductDto MapToDto(Product product)
        {
            // Map variants WITH their associated images
            var variantDtos = product.Variants?.Select(v => new NewProductVariantDto
            {
                Id = v.Id,
                Price = v.Price,
                Quantity = v.Quantity,
                Color = v.Color ?? "Default",
                Size = v.Size ?? "One Size",
                // Include images for this variant
                Images = product.Images?
                    .Where(img => img.VariantId == v.Id)
                    .Select(img => new NewProductImageDto
                {
                    ImageUrl = NormalizeOutgoingImage(img.ImageUrl ?? string.Empty) ?? string.Empty
                }).ToList() ?? new List<NewProductImageDto>()
            }).ToList() ?? new List<NewProductVariantDto>();

            // Default/product-level images (those without a variant)
            var defaultImageDtos = product.Images?
                .Where(img => img.VariantId == null)
                .Select(img => new NewProductImageDto
                {
                    ImageUrl = NormalizeOutgoingImage(img.ImageUrl ?? string.Empty) ?? string.Empty
                }).ToList() ?? new List<NewProductImageDto>();

            return new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                CategoryName = product.Category?.Name ?? "",
                Price = product.Price,
                IsOnSale = product.IsOnSale,
                SalePrice = product.SalePrice,
                IsDeleted = product.IsDeleted,
                DeletedAt = product.DeletedAt,
                Variants = variantDtos,
                Images = defaultImageDtos
            };
        }

        /// <summary>
        /// Decodes a base64 DataURL (data:image/jpeg;base64,...) and saves it to
        /// wwwroot/uploads/products/, returning the public URL path.
        /// </summary>
        public async Task<(int converted, int failed)> MigrateBase64ImagesToFilesAsync()
        {
            // Load only IDs to avoid pulling 32MB of base64 into memory at once
            var ids = await _context.ProductImages
                .Where(i => i.ImageUrl != null && i.ImageUrl.StartsWith("data:"))
                .Select(i => i.Id)
                .ToListAsync();

            int converted = 0, failed = 0;
            foreach (var id in ids)
            {
                try
                {
                    var img = await _context.ProductImages.FindAsync(id);
                    if (img == null) continue;

                    var filePath = await SaveBase64ImageAsync(img.ImageUrl!);
                    img.ImageUrl = filePath;
                    await _context.SaveChangesAsync();

                    // Detach to free the large base64 string from memory
                    _context.Entry(img).State = Microsoft.EntityFrameworkCore.EntityState.Detached;
                    converted++;
                }
                catch
                {
                    failed++;
                }
            }

            return (converted, failed);
        }

        private async Task<string> SaveBase64ImageAsync(string dataUrl)
        {
            // dataUrl format: "data:<mime>;base64,<data>"
            var commaIdx = dataUrl.IndexOf(',');
            if (commaIdx < 0) return dataUrl; // not valid DataURL, return as-is

            var meta = dataUrl[..commaIdx];          // e.g. "data:image/jpeg;base64"
            var base64Data = dataUrl[(commaIdx + 1)..].Trim();

            // Handle malformed data URLs that actually contain a file path after base64,
            // e.g. data:image/jpeg;base64,/uploads/products/file.png
            if (IsUploadsPath(base64Data)) return EnsureLeadingSlashAndNormalizeUploads(base64Data);
            if (base64Data.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return base64Data;

            byte[] bytes;
            try
            {
                bytes = Convert.FromBase64String(base64Data);
            }
            catch
            {
                return dataUrl;
            }

            // Determine extension from MIME
            var ext = ".jpg";
            if (meta.Contains("png"))  ext = ".png";
            else if (meta.Contains("webp")) ext = ".webp";
            else if (meta.Contains("svg"))  ext = ".svg";

            var fileName = $"product_{Guid.NewGuid():N}{ext}";
            var uploadsDir = Path.Combine(
                _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"),
                "uploads", "products");
            Directory.CreateDirectory(uploadsDir);

            var filePath = Path.Combine(uploadsDir, fileName);
            await File.WriteAllBytesAsync(filePath, bytes);

            return $"/uploads/products/{fileName}";
        }

        private async Task<string?> NormalizeIncomingImageAsync(string? rawImage)
        {
            if (string.IsNullOrWhiteSpace(rawImage))
                return null;

            var value = rawImage.Trim();

            if (value.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                return value;

            if (value.StartsWith('/'))
                return value;

            if (value.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
                return $"/{value}";

            if (value.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    return await SaveBase64ImageAsync(value);
                }
                catch
                {
                    return value;
                }
            }

            return value;
        }

        private static string? NormalizeOutgoingImage(string? rawImage)
        {
            if (string.IsNullOrWhiteSpace(rawImage))
                return rawImage;

            var value = rawImage.Trim();

            if (value.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                const string base64Marker = "base64,";
                var markerIndex = value.IndexOf(base64Marker, StringComparison.OrdinalIgnoreCase);
                if (markerIndex >= 0)
                {
                    var payload = value[(markerIndex + base64Marker.Length)..].Trim();
                    if (IsUploadsPath(payload)) return EnsureLeadingSlashAndNormalizeUploads(payload);
                    if (payload.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return payload;
                }
            }

            if (value.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase))
                return $"/{value}";

            return value;
        }

        private static bool IsUploadsPath(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return false;
            var normalized = input.Trim().Replace('\\', '/').TrimStart('/');
            return normalized.StartsWith("uploads/", StringComparison.OrdinalIgnoreCase)
                   || normalized.StartsWith("wwwroot/uploads/", StringComparison.OrdinalIgnoreCase);
        }

        private static string EnsureLeadingSlashAndNormalizeUploads(string input)
        {
            var normalized = input.Trim().Replace('\\', '/').TrimStart('/');
            if (normalized.StartsWith("wwwroot/", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized["wwwroot/".Length..];
            }
            return $"/{normalized}";
        }
    }
}
