using DavesShopAPI.Data;
using DavesShopAPI.Interfaces;
using DavesShopAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace DavesShopAPI.Services
{
    public class OrderService : IOrderService
    {
        private readonly ShopDbContext _context;

        public OrderService(ShopDbContext context)
        {
            _context = context;
        }

        public async Task<OrderResponse> GetCartAsync(int userId)
        {
            Order? cart = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.UserId == userId && o.Status == OrderStatus.Cart);

            if (cart == null)
            {
                cart = new Order
                {
                    UserId = userId,
                    Status = OrderStatus.Cart,
                    TotalAmount = 0
                };
                _context.Orders.Add(cart);
                await _context.SaveChangesAsync();
            }

            return MapToOrderResponse(cart);
        }

        public async Task<OrderResponse> AddToCartAsync(int userId, AddToCartRequest request)
        {
            Product? product = await _context.Products.FindAsync(request.ProductId);
            if (product == null)
            {
                throw new InvalidOperationException("Product not found");
            }

            if (product.StockQuantity < request.Quantity)
            {
                throw new InvalidOperationException("Insufficient stock");
            }

            Order? cart = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.UserId == userId && o.Status == OrderStatus.Cart);

            if (cart == null)
            {
                cart = new Order
                {
                    UserId = userId,
                    Status = OrderStatus.Cart,
                    TotalAmount = 0
                };
                _context.Orders.Add(cart);
            }

            OrderItem? existingItem = cart.OrderItems.FirstOrDefault(oi => oi.ProductId == request.ProductId);
            if (existingItem != null)
            {
                existingItem.Quantity += request.Quantity;
                existingItem.Subtotal = existingItem.Quantity * existingItem.UnitPrice;
                existingItem.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                OrderItem orderItem = new OrderItem
                {
                    ProductId = request.ProductId,
                    Quantity = request.Quantity,
                    UnitPrice = product.Price,
                    Subtotal = product.Price * request.Quantity
                };
                cart.OrderItems.Add(orderItem);
            }

            cart.TotalAmount = cart.OrderItems.Sum(oi => oi.Subtotal);
            cart.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return MapToOrderResponse(cart);
        }

        public async Task<OrderResponse> UpdateCartItemAsync(int userId, int orderItemId, UpdateCartItemRequest request)
        {
            Order? cart = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.UserId == userId && o.Status == OrderStatus.Cart);

            if (cart == null)
            {
                throw new InvalidOperationException("Cart not found");
            }

            OrderItem? orderItem = cart.OrderItems.FirstOrDefault(oi => oi.Id == orderItemId);
            if (orderItem == null)
            {
                throw new InvalidOperationException("Item not found in cart");
            }

            Product? product = await _context.Products.FindAsync(orderItem.ProductId);
            if (product == null)
            {
                throw new InvalidOperationException("Product not found");
            }

            if (product.StockQuantity < request.Quantity)
            {
                throw new InvalidOperationException("Insufficient stock");
            }

            orderItem.Quantity = request.Quantity;
            orderItem.Subtotal = orderItem.Quantity * orderItem.UnitPrice;
            orderItem.UpdatedAt = DateTime.UtcNow;

            cart.TotalAmount = cart.OrderItems.Sum(oi => oi.Subtotal);
            cart.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return MapToOrderResponse(cart);
        }

        public async Task<bool> RemoveFromCartAsync(int userId, int orderItemId)
        {
            Order? cart = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.UserId == userId && o.Status == OrderStatus.Cart);

            if (cart == null)
            {
                return false;
            }

            OrderItem? orderItem = cart.OrderItems.FirstOrDefault(oi => oi.Id == orderItemId);
            if (orderItem == null)
            {
                return false;
            }

            cart.OrderItems.Remove(orderItem);
            cart.TotalAmount = cart.OrderItems.Sum(oi => oi.Subtotal);
            cart.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> ClearCartAsync(int userId)
        {
            Order? cart = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.UserId == userId && o.Status == OrderStatus.Cart);

            if (cart == null)
            {
                return false;
            }

            cart.OrderItems.Clear();
            cart.TotalAmount = 0;
            cart.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<OrderResponse> CheckoutAsync(int userId, CheckoutRequest request)
        {
            // Use a transaction to ensure atomicity and prevent race conditions
            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);

            try
            {
                Order? cart = await _context.Orders
                    .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                    .FirstOrDefaultAsync(o => o.UserId == userId && o.Status == OrderStatus.Cart);

                if (cart == null || !cart.OrderItems.Any())
                {
                    throw new InvalidOperationException("Cart is empty");
                }

                // Get product IDs from cart
                List<int> productIds = cart.OrderItems.Select(oi => oi.ProductId).ToList();

                // Lock the product rows for update to prevent concurrent modifications
                // Build parameterized SQL query for row-level locking
                Dictionary<int, Product> products = new Dictionary<int, Product>();

                if (productIds.Any())
                {
                    // For SQL Server, use explicit row locking with proper parameterization
                    // Build the parameter list dynamically
                    List<object> parameters = new List<object>();
                    List<string> parameterNames = new List<string>();

                    for (int i = 0; i < productIds.Count; i++)
                    {
                        parameterNames.Add($"{{{i}}}");
                        parameters.Add(productIds[i]);
                    }

                    string sql = $@"
                        SELECT * FROM Products WITH (UPDLOCK, ROWLOCK) 
                        WHERE Id IN ({string.Join(",", parameterNames)})";

                    List<Product> productList = await _context.Products
                        .FromSqlRaw(sql, parameters.ToArray())
                        .ToListAsync();

                    products = productList.ToDictionary(p => p.Id);
                }

                // Validate ALL items for stock availability with locked rows
                List<StockValidationError> stockErrors = new List<StockValidationError>();
                foreach (OrderItem item in cart.OrderItems)
                {
                    if (products.TryGetValue(item.ProductId, out Product? product))
                    {
                        if (product.StockQuantity < item.Quantity)
                        {
                            stockErrors.Add(new StockValidationError
                            {
                                ProductId = item.ProductId,
                                ProductName = product.Name,
                                RequestedQuantity = item.Quantity,
                                AvailableStock = product.StockQuantity
                            });
                        }
                    }
                    else
                    {
                        stockErrors.Add(new StockValidationError
                        {
                            ProductId = item.ProductId,
                            ProductName = item.Product?.Name ?? "Unknown",
                            RequestedQuantity = item.Quantity,
                            AvailableStock = 0
                        });
                    }
                }

                // If any stock issues found, throw exception (rollback handled by catch block)
                if (stockErrors.Any())
                {
                    throw new InsufficientStockException(stockErrors);
                }

                // Only if ALL items are available, proceed with stock decrement
                foreach (OrderItem item in cart.OrderItems)
                {
                    if (products.TryGetValue(item.ProductId, out Product? product))
                    {
                        product.StockQuantity -= item.Quantity;
                        product.UpdatedAt = DateTime.UtcNow;
                    }
                }

                cart.Status = OrderStatus.Confirmed;
                cart.ShippingAddress = request.ShippingAddress;
                cart.PaymentMethod = request.PaymentMethod;
                cart.ConfirmedAt = DateTime.UtcNow;
                cart.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return MapToOrderResponse(cart);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<OrderResponse?> GetOrderByIdAsync(int userId, int orderId)
        {
            Order? order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

            return order == null ? null : MapToOrderResponse(order);
        }

        public async Task<List<OrderResponse>> GetUserOrdersAsync(int userId, bool includeCart = false)
        {
            IQueryable<Order> query = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Where(o => o.UserId == userId);

            if (!includeCart)
            {
                query = query.Where(o => o.Status != OrderStatus.Cart);
            }

            List<Order> orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();

            return orders.Select(MapToOrderResponse).ToList();
        }

        public async Task<bool> CancelOrderAsync(int userId, int orderId)
        {
            Order? order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

            if (order == null || order.Status == OrderStatus.Cart || order.Status == OrderStatus.Cancelled)
            {
                return false;
            }

            if (order.Status == OrderStatus.Shipped || order.Status == OrderStatus.Delivered)
            {
                throw new InvalidOperationException("Cannot cancel a shipped or delivered order");
            }

            foreach (OrderItem item in order.OrderItems)
            {
                item.Product.StockQuantity += item.Quantity;
                item.Product.UpdatedAt = DateTime.UtcNow;
            }

            order.Status = OrderStatus.Cancelled;
            order.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        // Admin methods
        public async Task<List<OrderResponse>> GetAllOrdersAsync(bool includeCart = false)
        {
            IQueryable<Order> query = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product);

            if (!includeCart)
            {
                query = query.Where(o => o.Status != OrderStatus.Cart);
            }

            List<Order> orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();

            return orders.Select(MapToOrderResponse).ToList();
        }

        public async Task<OrderResponse?> GetOrderByIdAdminAsync(int orderId)
        {
            Order? order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            return order == null ? null : MapToOrderResponse(order);
        }

        private OrderResponse MapToOrderResponse(Order order)
        {
            return new OrderResponse
            {
                Id = order.Id,
                UserId = order.UserId,
                Status = order.Status,
                TotalAmount = order.TotalAmount,
                ShippingAddress = order.ShippingAddress,
                PaymentMethod = order.PaymentMethod,
                CreatedAt = order.CreatedAt,
                UpdatedAt = order.UpdatedAt,
                ConfirmedAt = order.ConfirmedAt,
                Items = order.OrderItems.Select(oi => new OrderItemResponse
                {
                    Id = oi.Id,
                    ProductId = oi.ProductId,
                    ProductName = oi.Product?.Name ?? string.Empty,
                    Quantity = oi.Quantity,
                    UnitPrice = oi.UnitPrice,
                    Subtotal = oi.Subtotal
                }).ToList()
            };
        }
    }
}
