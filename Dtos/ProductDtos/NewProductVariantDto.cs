using System.ComponentModel.DataAnnotations;

namespace E_Commerce.Dtos.ProductDtos
{
    public class NewProductVariantDto
    {
        public int Id { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        public string? Color { get; set; }
        public string? Size { get; set; }
        
        // Indices of uploaded images that belong to this variant (0-based)
        // Example: [0, 1] means images[0] and images[1] belong to this variant
        public List<int>? ImageIndices { get; set; }
        
        // Images for this specific variant (populated on retrieval)
        public List<NewProductImageDto>? Images { get; set; }
    }
}
