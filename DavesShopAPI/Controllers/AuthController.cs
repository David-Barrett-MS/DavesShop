using DavesShopAPI.Interfaces;
using DavesShopAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DavesShopAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            AuthResponse? result = await _authService.RegisterAsync(request);

            if (result == null)
            {
                return BadRequest(new { message = "Username or email already exists" });
            }

            return Ok(result);
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            AuthResponse? result = await _authService.LoginAsync(request);

            if (result == null)
            {
                return Unauthorized(new { message = "Invalid username or password" });
            }

            return Ok(result);
        }

        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] int userId)
        {
            bool result = await _authService.LogoutAsync(userId);

            if (!result)
            {
                return NotFound(new { message = "User not found" });
            }

            return Ok(new { message = "Logged out successfully" });
        }

        [HttpDelete("user/{userId}")]
        [Authorize]
        public async Task<IActionResult> DeleteUser(int userId)
        {
            // Get the current user's ID from the token
            string? currentUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(currentUserIdClaim) || !int.TryParse(currentUserIdClaim, out int currentUserId))
            {
                return Unauthorized(new { message = "Invalid authentication token" });
            }

            // Check if user is an admin or deleting their own account
            bool isAdmin = User.IsInRole("Admin");
            bool isDeletingOwnAccount = currentUserId == userId;

            if (!isAdmin && !isDeletingOwnAccount)
            {
                return Forbid(); // 403 Forbidden - authenticated but not authorized
            }

            bool result = await _authService.DeleteUserAsync(userId);

            if (!result)
            {
                return NotFound(new { message = "User not found" });
            }

            return Ok(new { message = "User deleted successfully" });
        }
    }
}
