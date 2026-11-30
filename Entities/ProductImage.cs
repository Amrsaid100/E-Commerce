using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace E_Commerce.Entities
{
    public class ProductImage
    {
        [Key]
        public int Id { get; set; }
        [Required]
        [ForeignKey("Product")]
        public int ProductId { get; set; }
        public Product? Product { get; set; }
        
        // Optional: variant this image belongs to (null = default image)
        [ForeignKey("ProductVariant")]
        public int? VariantId { get; set; }
        public ProductVariant? ProductVariant { get; set; }
        
        [Required]
        public string? ImageUrl { get; set; }
    }
}
