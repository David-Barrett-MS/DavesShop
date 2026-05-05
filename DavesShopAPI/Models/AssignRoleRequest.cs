using System.ComponentModel.DataAnnotations;

namespace DavesShopAPI.Models
{
    public class AssignRoleRequest
    {
        [Required]
        public int UserId { get; set; }

        [Required]
        public required string RoleName { get; set; }
    }
}
