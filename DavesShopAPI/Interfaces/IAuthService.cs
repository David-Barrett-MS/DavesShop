using DavesShopAPI.Models;

namespace DavesShopAPI.Interfaces
{
    public interface IAuthService
    {
        Task<AuthResponse?> RegisterAsync(RegisterRequest request);
        Task<AuthResponse?> LoginAsync(LoginRequest request);
        Task<bool> LogoutAsync(int userId);
        Task<bool> DeleteUserAsync(int userId);
    }
}
