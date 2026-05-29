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
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrderController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        private int GetUserId()
        {
            string? userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.Parse(userIdClaim ?? "0");
        }

        [HttpGet("cart")]
        public async Task<ActionResult<OrderResponse>> GetCart()
        {
            try
            {
                int userId = GetUserId();
                OrderResponse cart = await _orderService.GetCartAsync(userId);
                return Ok(cart);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPost("cart/items")]
        public async Task<ActionResult<OrderResponse>> AddToCart([FromBody] AddToCartRequest request)
        {
            try
            {
                int userId = GetUserId();
                OrderResponse cart = await _orderService.AddToCartAsync(userId, request);
                return Ok(cart);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPut("cart/items/{orderItemId}")]
        public async Task<ActionResult<OrderResponse>> UpdateCartItem(int orderItemId, [FromBody] UpdateCartItemRequest request)
        {
            try
            {
                int userId = GetUserId();
                OrderResponse cart = await _orderService.UpdateCartItemAsync(userId, orderItemId, request);
                return Ok(cart);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpDelete("cart/items/{orderItemId}")]
        public async Task<IActionResult> RemoveFromCart(int orderItemId)
        {
            try
            {
                int userId = GetUserId();
                bool result = await _orderService.RemoveFromCartAsync(userId, orderItemId);
                if (!result)
                {
                    return NotFound(new { message = "Item not found in cart" });
                }
                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpDelete("cart")]
        public async Task<IActionResult> ClearCart()
        {
            try
            {
                int userId = GetUserId();
                bool result = await _orderService.ClearCartAsync(userId);
                if (!result)
                {
                    return NotFound(new { message = "Cart not found" });
                }
                return NoContent();
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPost("checkout")]
        public async Task<ActionResult<OrderResponse>> Checkout([FromBody] CheckoutRequest request)
        {
            try
            {
                int userId = GetUserId();
                OrderResponse order = await _orderService.CheckoutAsync(userId, request);
                return Ok(order);
            }
            catch (InsufficientStockException ex)
            {
                return BadRequest(new 
                { 
                    message = ex.Message,
                    stockErrors = ex.StockErrors
                });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<ActionResult<List<OrderResponse>>> GetOrders([FromQuery] bool includeCart = false)
        {
            try
            {
                int userId = GetUserId();
                List<OrderResponse> orders = await _orderService.GetUserOrdersAsync(userId, includeCart);
                return Ok(orders);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("{orderId}")]
        public async Task<ActionResult<OrderResponse>> GetOrderById(int orderId)
        {
            try
            {
                int userId = GetUserId();
                OrderResponse? order = await _orderService.GetOrderByIdAsync(userId, orderId);
                if (order == null)
                {
                    return NotFound(new { message = "Order not found" });
                }
                return Ok(order);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpPost("{orderId}/cancel")]
        public async Task<IActionResult> CancelOrder(int orderId)
        {
            try
            {
                int userId = GetUserId();
                bool result = await _orderService.CancelOrderAsync(userId, orderId);
                if (!result)
                {
                    return NotFound(new { message = "Order not found or cannot be cancelled" });
                }
                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        // Admin endpoints
        [HttpGet("admin/all")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<OrderResponse>>> GetAllOrdersAdmin([FromQuery] bool includeCart = false)
        {
            try
            {
                List<OrderResponse> allOrders = await _orderService.GetAllOrdersAsync(includeCart);
                return Ok(allOrders);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }

        [HttpGet("admin/{orderId}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<OrderResponse>> GetOrderByIdAdmin(int orderId)
        {
            try
            {
                OrderResponse? order = await _orderService.GetOrderByIdAdminAsync(orderId);
                if (order == null)
                {
                    return NotFound(new { message = "Order not found" });
                }
                return Ok(order);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}
