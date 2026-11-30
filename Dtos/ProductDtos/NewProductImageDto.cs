namespace E_Commerce.Dtos.ProductDtos
{
    public class NewProductImageDto
    {
        // Base64 encoded image data (e.g., "data:image/jpeg;base64,...")
        public string? ImageData { get; set; }
        
        // Optional: image URL (for existing images)
        public string? ImageUrl { get; set; }
    }
}
