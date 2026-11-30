namespace E_Commerce.Dtos.ProductDtos
{
    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string CategoryName { get; set; }
        public decimal Price { get; set; }
        public bool IsOnSale { get; set; }
        public decimal? SalePrice { get; set; }
        public decimal ShippingCost { get; set; }
        // Soft-delete info (for admin/audit views)
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }
        public List<NewProductVariantDto>? Variants { get; set; }
        public List<NewProductImageDto>? Images { get; set; } // Make nullable - optional for updates
    }
}
