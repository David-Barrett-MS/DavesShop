using DavesShopAPI.Models;

namespace DavesShopAPI.Interfaces
{
    public interface IOrderService
    {
        Task<OrderResponse> GetCartAsync(int userId);
        Task<OrderResponse> AddToCartAsync(int userId, AddToCartRequest request);
        Task<OrderResponse> UpdateCartItemAsync(int userId, int orderItemId, UpdateCartItemRequest request);
        Task<bool> RemoveFromCartAsync(int userId, int orderItemId);
        Task<bool> ClearCartAsync(int userId);
        Task<OrderResponse> CheckoutAsync(int userId, CheckoutRequest request);
        Task<OrderResponse?> GetOrderByIdAsync(int userId, int orderId);
        Task<List<OrderResponse>> GetUserOrdersAsync(int userId, bool includeCart = false);
        Task<bool> CancelOrderAsync(int userId, int orderId);

        // Admin methods
        Task<List<OrderResponse>> GetAllOrdersAsync(bool includeCart = false);
        Task<OrderResponse?> GetOrderByIdAdminAsync(int orderId);
    }
}
