using System.ComponentModel.DataAnnotations;

namespace DavesShopAPI.xUnit.Tests.Models
{
    public class UpdateProductRequest
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public decimal? Price { get; set; }
        public int? StockQuantity { get; set; }
        public int? CategoryId { get; set; }
        public string? ImageUrl { get; set; }
    }
}

