# Orders and Shopping Cart Implementation

## Overview
The Orders and Shopping Cart functionality has been successfully implemented for Dave's Shop API. The implementation uses a unified approach where the shopping cart is an order with a `Cart` status that gets converted to a confirmed order during checkout.

## Database Schema

### Orders Table
- **Id**: Primary key
- **UserId**: Foreign key to Users table
- **Status**: Enum (Cart, Pending, Confirmed, Processing, Shipped, Delivered, Cancelled)
- **TotalAmount**: Decimal(18,2) - Total order amount
- **ShippingAddress**: String (500) - Delivery address
- **PaymentMethod**: String (50) - Payment method used
- **CreatedAt**: DateTime - Order creation timestamp
- **UpdatedAt**: DateTime? - Last update timestamp
- **ConfirmedAt**: DateTime? - When cart was converted to order

### OrderItems Table
- **Id**: Primary key
- **OrderId**: Foreign key to Orders table
- **ProductId**: Foreign key to Products table
- **Quantity**: Integer - Number of items
- **UnitPrice**: Decimal(18,2) - Price at time of order
- **Subtotal**: Decimal(18,2) - Quantity × UnitPrice
- **CreatedAt**: DateTime - Item creation timestamp
- **UpdatedAt**: DateTime? - Last update timestamp

### Indexes
- `IX_Orders_UserId_Status`: Composite index for efficient cart/order queries
- `IX_OrderItems_OrderId_ProductId`: Composite index for order item lookups

## API Endpoints

### Cart Management
- **GET** `/api/order/cart` - Get current user's cart
- **POST** `/api/order/cart/items` - Add item to cart
- **PUT** `/api/order/cart/items/{orderItemId}` - Update cart item quantity
- **DELETE** `/api/order/cart/items/{orderItemId}` - Remove item from cart
- **DELETE** `/api/order/cart` - Clear entire cart

### Order Management
- **POST** `/api/order/checkout` - Convert cart to confirmed order
- **GET** `/api/order` - Get user's order history (excludes cart by default)
- **GET** `/api/order/{orderId}` - Get specific order details
- **POST** `/api/order/{orderId}/cancel` - Cancel an order (restores stock)

## Key Features

### Shopping Cart
- Automatic cart creation for users
- Add products with quantity validation
- Update quantities with stock validation
- Remove individual items or clear entire cart
- Cart persists across sessions
- Real-time total amount calculation

### Order Processing
- Checkout converts cart to confirmed order
- Stock quantities are reduced on checkout
- Unit prices are captured at time of order (protects against future price changes)
- Order includes shipping address and payment method

### Order Management
- View order history (excluding active cart)
- Cancel orders (before shipping)
- Stock is restored when order is cancelled
- Cannot cancel shipped or delivered orders

### Business Rules
1. **Stock Validation**: All cart operations validate product availability
2. **Price Preservation**: Unit prices are captured at time of order to protect against price changes
3. **Automatic Calculations**: Subtotals and total amounts are calculated automatically
4. **Soft Delete Support**: Integration with product soft delete (DateDeleted field)
5. **User Isolation**: All operations are user-scoped using JWT authentication

## Models

### Request Models
- `AddToCartRequest`: ProductId, Quantity
- `UpdateCartItemRequest`: Quantity
- `CheckoutRequest`: ShippingAddress, PaymentMethod

### Response Models
- `OrderResponse`: Complete order details with items
- `OrderItemResponse`: Individual item details including product name

## Service Layer
- **IOrderService**: Interface defining all order/cart operations
- **OrderService**: Implementation with full business logic
- Database operations use Entity Framework Core with proper relationship loading

## Security
- All endpoints require JWT authentication (`[Authorize]` attribute)
- User ID is extracted from JWT claims
- Users can only access their own carts and orders

## Usage Example

### Add to Cart
```json
POST /api/order/cart/items
{
  "productId": 1,
  "quantity": 2
}
```

### Checkout
```json
POST /api/order/checkout
{
  "shippingAddress": "123 Main St, City, Country",
  "paymentMethod": "Credit Card"
}
```

## OrderStatus Enum Values
- **Cart**: Active shopping cart (not yet ordered)
- **Pending**: Order placed but awaiting confirmation
- **Confirmed**: Order confirmed and payment received
- **Processing**: Order being prepared
- **Shipped**: Order dispatched for delivery
- **Delivered**: Order successfully delivered
- **Cancelled**: Order cancelled (stock restored)

## Migration Files
- `20260421160231_AddOrdersAndOrderItems.cs`: Initial tables creation
- `20260421160505_UpdateOrdersAndOrderItemsTables.cs`: Table name corrections

## Dependencies
- Entity Framework Core
- ASP.NET Core Web API
- JWT Authentication
- SQL Server

## Next Steps / Potential Enhancements
1. Add order status tracking and updates (admin functionality)
2. Implement email notifications for order confirmation
3. Add payment gateway integration
4. Implement order search and filtering
5. Add admin endpoints for order management
6. Implement order reporting and analytics
7. Add support for order notes/comments
8. Implement shipping tracking integration
