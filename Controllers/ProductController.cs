using E_Commerce.Dtos.Helpers;
using E_Commerce.Dtos.ProductDtos;
using E_Commerce.Services.FileStorage;
using E_Commerce.Services.ProductService;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace E_Commerce.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductController : ControllerBase
    {
        private readonly IProductService _prodService;
        private readonly IFileStorageService _fileStorage;
        private readonly ILogger<ProductController> _logger;

        public ProductController(IProductService prodService, IFileStorageService fileStorage, ILogger<ProductController> logger)
        {
            _prodService = prodService;
            _fileStorage = fileStorage;
            _logger = logger;
        }

        // GET: /api/product?pageNumber=1&pageSize=12&categoryName=Men&search=shirt
        // Supports pagination, filtering by category, and search
        [HttpGet]
        [ResponseCache(Duration = 300, Location = ResponseCacheLocation.Any)] // 5 minutes
        public async Task<IActionResult> GetProducts(
            [FromQuery] PaginationParams paginationParams,
            [FromQuery] string? categoryName,
            [FromQuery] string? search)
        {
            try
            {
                var pagedResult = await _prodService.GetPagedProductsAsync(paginationParams, categoryName, search);

                if (pagedResult.Data == null || !pagedResult.Data.Any())
                {
                    return Ok(new PagedResult<ProductDto>(
                        paginationParams.PageNumber,
                        paginationParams.PageSize,
                        0,
                        new List<ProductDto>()
                    ));
                }

                return Ok(pagedResult);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error retrieving products", error = ex.Message });
            }
        }

        // GET: /api/product/{id}
        // Get a single product by ID
        [HttpGet("{id:int}")]
        [ResponseCache(Duration = 3600, Location = ResponseCacheLocation.Any)] // 1 hour
        public async Task<IActionResult> GetProductById(int id)
        {
            try
            {
                var product = await _prodService.GetProductByIdAsync(id);
                if (product == null)
                    return NotFound(new { message = $"Product with ID {id} not found." });

                return Ok(product);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error retrieving product", error = ex.Message });
            }
        }

        // GET: /api/product/all
        // Admin/Owner listing endpoint to see all products (without pagination)
        [HttpGet("all")]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                // Admin view: include deleted products so audits can see removed items
                var items = await _prodService.GetAllProductsAsync(includeDeleted: true);
                return Ok(items);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error retrieving all products", error = ex.Message });
            }
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> AddProduct([FromForm] NewProductFormDto productForm)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    var errors = ModelState.Values.SelectMany(v => v.Errors);
                    return BadRequest(new { message = "Invalid data", errors = errors.Select(e => e.ErrorMessage) });
                }

                if (string.IsNullOrWhiteSpace(productForm.Name) ||
                    string.IsNullOrWhiteSpace(productForm.Description) ||
                    string.IsNullOrWhiteSpace(productForm.CategoryName) ||
                    productForm.Price <= 0)
                {
                    return BadRequest(new { message = "Name, Description, CategoryName, and Price are required" });
                }

                // Parse IsOnSale from form (form data sends strings; ensure robust binding)
                var isOnSale = productForm.IsOnSale;
                if (Request.Form.ContainsKey("isOnSale"))
                {
                    var isOnSaleStr = Request.Form["isOnSale"].ToString();
                    isOnSale = string.Equals(isOnSaleStr, "true", StringComparison.OrdinalIgnoreCase) || isOnSaleStr == "1";
                }
                // Parse SalePrice from form when on sale
                decimal? salePrice = productForm.SalePrice;
                if (isOnSale && Request.Form.ContainsKey("salePrice"))
                {
                    var salePriceStr = Request.Form["salePrice"].ToString();
                    if (!string.IsNullOrWhiteSpace(salePriceStr) && decimal.TryParse(salePriceStr, out var parsed))
                        salePrice = parsed;
                }

                var product = new NewProductDto
                {
                    Name = productForm.Name,
                    Description = productForm.Description,
                    CategoryName = productForm.CategoryName,
                    Price = productForm.Price,
                    IsOnSale = isOnSale,
                    SalePrice = salePrice,
                    ShippingCost = productForm.ShippingCost,
                    Variants = new List<NewProductVariantDto>(),
                    Images = new List<NewProductImageDto>()
                };

                List<string>? imageColors = null;
                if (!string.IsNullOrWhiteSpace(productForm.ImageColorsJson))
                {
                    try
                    {
                        imageColors = JsonSerializer.Deserialize<List<string>>(
                            productForm.ImageColorsJson,
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    }
                    catch
                    {
                        imageColors = null;
                    }
                }

                // Build variants: use VariantsJson (all variants) if provided, else single variant fields
                if (!string.IsNullOrWhiteSpace(productForm.VariantsJson))
                {
                    try
                    {
                        var variantList = JsonSerializer.Deserialize<List<NewProductVariantDto>>(
                            productForm.VariantsJson,
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                        if (variantList != null && variantList.Any())
                        {
                            foreach (var v in variantList)
                            {
                                product.Variants.Add(new NewProductVariantDto
                                {
                                    Price = v.Price > 0 ? v.Price : productForm.Price,
                                    Quantity = v.Quantity > 0 ? v.Quantity : 10,
                                    Color = v.Color ?? "Default",
                                    Size = v.Size ?? "One Size",
                                    ImageIndices = v.ImageIndices ?? new List<int>()
                                });
                            }
                        }
                    }
                    catch
                    {
                        // Fallback to single variant if JSON is malformed
                        product.Variants.Add(new NewProductVariantDto
                        {
                            Price = productForm.VariantPrice > 0 ? productForm.VariantPrice : productForm.Price,
                            Quantity = productForm.VariantQuantity > 0 ? productForm.VariantQuantity : 10,
                            Color = productForm.VariantColor ?? "Default",
                            Size = productForm.VariantSize ?? "One Size"
                        });
                    }
                }
                else
                {
                    // Original single-variant path
                    var variant = new NewProductVariantDto
                    {
                        Price = productForm.VariantPrice > 0 ? productForm.VariantPrice : productForm.Price,
                        Quantity = productForm.VariantQuantity > 0 ? productForm.VariantQuantity : 10,
                        Color = productForm.VariantColor ?? "Default",
                        Size = productForm.VariantSize ?? "One Size"
                    };
                    product.Variants.Add(variant);
                }

                // Save uploaded images as files on disk — store URL path, NOT base64
                // All images are indexed; variants will reference them by index
                if (productForm.Images != null && productForm.Images.Count > 0)
                {
                    var imageIndex = 0;
                    foreach (var file in productForm.Images)
                    {
                        try
                        {
                            var imageUrl = await _fileStorage.SaveFileAsync(file, "products");
                            product.Images.Add(new NewProductImageDto { ImageData = imageUrl });
                        }
                        catch (ArgumentException imgEx)
                        {
                            return BadRequest(new { message = $"Image error: {imgEx.Message}" });
                        }
                        catch (Exception imgEx)
                        {
                            _logger.LogWarning(imgEx, "File-system image save failed for {FileName}. Falling back to data URL storage.", file?.FileName);
                            try
                            {
                                if (file == null)
                                    continue;

                                var dataUrl = await ToDataUrlAsync(file);
                                product.Images.Add(new NewProductImageDto { ImageData = dataUrl });
                            }
                            catch (Exception fallbackEx)
                            {
                                _logger.LogError(fallbackEx, "Fallback data URL conversion failed for {FileName}.", file?.FileName);
                                return StatusCode(500, new
                                {
                                    message = "Image processing failed while creating product",
                                    file = file?.FileName,
                                    error = fallbackEx.Message
                                });
                            }
                        }

                        imageIndex++;
                    }
                }

                var created = await _prodService.AddProductAsync(product);
                
                return CreatedAtAction(nameof(GetProductById), new { id = created.Id }, created);
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Product creation validation failed.");
                return BadRequest(new { message = ex.Message });
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error while creating product.");
                return StatusCode(500, new { message = "Database error while creating product", error = ex.InnerException?.Message ?? ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while creating product.");
                return StatusCode(500, new { message = "Error creating product", error = ex.Message, innerError = ex.InnerException?.Message });
            }
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> UpdateProduct(int id, [FromBody] ProductDto productDto)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                return BadRequest(new { message = "Invalid data", errors });
            }

            // Only validate required fields
            if (string.IsNullOrWhiteSpace(productDto.Name) || 
                string.IsNullOrWhiteSpace(productDto.Description) || 
                productDto.Price <= 0)
            {
                return BadRequest(new { message = "Name, Description and Price are required and must be valid" });
            }

            try
            {
                var updated = await _prodService.UpdateProductAsync(id, productDto);
                if (!updated)
                {
                    return NotFound(new { message = "Product not found." });
                }

                var updatedProduct = await _prodService.GetProductByIdAsync(id);

                if (updatedProduct != null)
                    return Ok(updatedProduct);
                else
                    return Ok(new { message = "Product updated successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error updating product", error = ex.Message, innerError = ex.InnerException?.Message });
            }
        }

        private static async Task<string> ToDataUrlAsync(IFormFile file)
        {
            await using var ms = new MemoryStream();
            await file.CopyToAsync(ms);
            var bytes = ms.ToArray();
            var base64 = Convert.ToBase64String(bytes);

            var contentType = (file.ContentType ?? string.Empty)
                .Split(';', StringSplitOptions.RemoveEmptyEntries)[0]
                .Trim()
                .ToLowerInvariant();

            if (string.IsNullOrWhiteSpace(contentType) || contentType == "application/octet-stream")
            {
                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                contentType = ext switch
                {
                    ".png" => "image/png",
                    ".jpg" => "image/jpeg",
                    ".jpeg" => "image/jpeg",
                    ".svg" => "image/svg+xml",
                    ".webp" => "image/webp",
                    ".jfif" => "image/jpeg",
                    ".heic" => "image/heic",
                    ".heif" => "image/heif",
                    ".avif" => "image/avif",
                    _ => "image/jpeg"
                };
            }

            return $"data:{contentType};base64,{base64}";
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin,Owner")]
        public async Task<IActionResult> RemoveProduct(int id)
        {
            try
            {
                var removed = await _prodService.RemoveProductAsync(id);
                if (!removed)
                    return NotFound(new { message = "Product not found." });

                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error deleting product", error = ex.Message });
            }
        }

        // POST: /api/product/migrate-images
        // One-time admin utility: converts all base64 images stored in DB to files on disk.
        // Safe to call multiple times (already-migrated images are skipped).
        [HttpPost("migrate-images")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> MigrateImages()
        {
            try
            {
                var (converted, failed) = await _prodService.MigrateBase64ImagesToFilesAsync();
                return Ok(new { message = $"Migration complete.", converted, failed });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Migration failed", error = ex.Message });
            }
        }
    }
}
