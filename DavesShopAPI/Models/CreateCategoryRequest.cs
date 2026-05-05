using System.ComponentModel.DataAnnotations;

namespace DavesShopAPI.Models
{
    public class CreateCategoryRequest
    {
        [Required]
        [MaxLength(100)]
        public required string Name { get; set; }

        [MaxLength(500)]
        public string? Description { get; set; }
    }
}
