using System.ComponentModel.DataAnnotations;
using DavesShopAPI.Attributes;

namespace DavesShopAPI.Models
{
    public class CreateProductRequest
    {
        [Required]
        [MaxLength(200)]
        public required string Name { get; set; }

        [MaxLength(1000)]
        public string? Description { get; set; }

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Price must be greater than 0")]
        public decimal Price { get; set; }

        [Required]
        [Range(0, int.MaxValue, ErrorMessage = "Stock quantity cannot be negative")]
        public int StockQuantity { get; set; }

        [Required]
        public int CategoryId { get; set; }

        [MaxLength(2083)]
        [OptionalUrl(ErrorMessage = "ImageUrl must be a valid URL")]
        public string? ImageUrl { get; set; }
    }
}
