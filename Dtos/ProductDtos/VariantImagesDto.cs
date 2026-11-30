namespace E_Commerce.Dtos.ProductDtos
{
    /// <summary>
    /// Represents variant-specific images and their metadata.
    /// Used when creating/updating product variants with associated images.
    /// </summary>
    public class VariantImagesDto
    {
        // Index/ID of the variant this set of images belongs to (0-based or variant ID)
        public int VariantIndex { get; set; }

        // List of image URLs/data for this variant
        public List<string>? ImageUrls { get; set; }
    }
}
