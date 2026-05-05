using DavesShopAPI.Interfaces;
using DavesShopAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DavesShopAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class RoleController : ControllerBase
    {
        private readonly IRoleService _roleService;

        public RoleController(IRoleService roleService)
        {
            _roleService = roleService;
        }

        [HttpPost("assign")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AssignRole([FromBody] AssignRoleRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            string? adminUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (adminUserIdClaim == null || !int.TryParse(adminUserIdClaim, out int adminUserId))
            {
                return Unauthorized(new { message = "Invalid token" });
            }

            bool result = await _roleService.AssignRoleToUserAsync(request.UserId, request.RoleName, adminUserId);

            if (!result)
            {
                return BadRequest(new { message = "Failed to assign role. Either the user/role doesn't exist or you don't have admin permissions." });
            }

            return Ok(new { message = $"Role '{request.RoleName}' assigned successfully to user {request.UserId}" });
        }

        [HttpPost("remove")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RemoveRole([FromBody] AssignRoleRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            string? adminUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (adminUserIdClaim == null || !int.TryParse(adminUserIdClaim, out int adminUserId))
            {
                return Unauthorized(new { message = "Invalid token" });
            }

            bool result = await _roleService.RemoveRoleFromUserAsync(request.UserId, request.RoleName, adminUserId);

            if (!result)
            {
                return BadRequest(new { message = "Failed to remove role. Either the user/role doesn't exist or you don't have admin permissions." });
            }

            return Ok(new { message = $"Role '{request.RoleName}' removed successfully from user {request.UserId}" });
        }

        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserRoles(int userId)
        {
            List<string> roles = await _roleService.GetUserRolesAsync(userId);

            return Ok(new { userId, roles });
        }
    }
}
