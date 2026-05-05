# Dave's Shop API Integration Tests

This is a comprehensive test console application for the Dave's Shop API. It tests all major endpoints including authentication, product management, shopping cart, and checkout functionality.

## Features

- **Comprehensive Testing**: Tests all API endpoints with both authenticated and unauthenticated access
- **Automated Test Flow**: Follows a structured test scenario that mimics real-world usage
- **Detailed Logging**: All test results are logged to console and optionally saved to a text file
- **Error Handling**: Gracefully handles errors and provides detailed error messages
- **Test Result Tracking**: Tracks pass/fail/warning counts and provides a summary at the end

## Recent Updates

### Version 1.1
- **Fixed JSON Deserialization**: Updated `OrderResponse` model to correctly handle enum status values (returned as integers)
- **Improved Test Reporting**: Added comprehensive test result tracking with pass/fail/warning counts
- **Better Error Visibility**: Test failures are now properly reported in the final summary
- **Enhanced Status Display**: Status fields now display human-readable text (e.g., "Cart", "Pending", "Confirmed")

## Test Structure

The test suite follows this high-level structure:

### 1. Test Unauthenticated Access
Tests all endpoints without authentication to verify proper access control:
- GET `/api/product` (public - should succeed)
- GET `/api/product/categories` (public - should succeed)
- POST `/api/product` (admin only - should fail)
- GET `/api/order/cart` (authenticated - should fail)
- POST `/api/order/cart/items` (authenticated - should fail)
- POST `/api/order/checkout` (authenticated - should fail)

### 2. Admin Login and Product Upload
- Prompts for admin credentials (username and password)
- Logs in as administrator
- Fetches available product categories
- Creates 50 sample products with:
  - Random names from a predefined list
  - Random prices between $1.00 and $300.00
  - Random stock quantities between 0 and 200
  - Random category assignments
- Logs out when complete

### 3. Register New User
- Automatically generates a new user with timestamp-based username
- Registers the user through the API
- Logs out immediately after registration

### 4. User Shopping Flow
- Logs in as the newly registered user
- Lists all available products
- Randomly selects 5 products
- Adds them to the shopping cart with random quantities (1-5)
- Displays cart summary with total amount
- Completes checkout with test shipping address and payment method
- Logs out

## How to Run

### Prerequisites
- .NET 10.0 SDK installed
- Dave's Shop API running and accessible

### Running the Tests

1. **Start the Dave's Shop API**
   - Make sure the API is running (e.g., on `https://localhost:7123` or `http://localhost:5000`)
   - Note the base URL for the next step

2. **Run the Test Application**
   ```bash
   cd DavesShopAPI.Tests
   dotnet run
   ```

3. **Follow the Prompts**
   - Enter the API base URL when prompted (e.g., `https://localhost:7123`)
   - Enter admin credentials when prompted for Step 2
   - The rest of the test suite runs automatically

### Example Run

```
Enter the API base URL (e.g., https://localhost:7123 or http://localhost:5000): https://localhost:7123

================================================================================
  Dave's Shop API Integration Tests
================================================================================
[2024-04-23 14:30:15] [INFO] Starting comprehensive API testing suite...

================================================================================
  STEP 1: Testing Unauthenticated Access
================================================================================
...

================================================================================
  STEP 2: Admin Login and Product Upload
================================================================================
Enter admin username: admin
Enter admin password: ********
...

================================================================================
  STEP 3: Register New User
================================================================================
...

================================================================================
  STEP 4: User Shopping Flow
================================================================================
...

================================================================================
  Test Execution Summary
================================================================================
[2024-04-24 14:30:50] [INFO] Total Tests: 65
[2024-04-24 14:30:50] [INFO] Passed: 63
[2024-04-24 14:30:50] [INFO] Failed: 2
[2024-04-24 14:30:50] [INFO] Warnings: 2

[2024-04-24 14:30:50] [ERROR] ✗ Some tests failed. Review the log for details.
```

Note: The final summary now accurately reflects test results. If any tests fail, you'll see:
- Total number of tests executed
- Number of passed tests
- Number of failed tests
- Number of warnings
- A clear status message indicating success or failure

## Log Files

Test results are automatically saved to a timestamped log file in the format:
```
test_log_YYYYMMDD_HHMMSS.txt
```

The log file contains:
- All console output
- Timestamps for each operation
- Success/Error indicators
- Detailed request/response information

## Project Structure

```
DavesShopAPI.Tests/
├── Models/                  # API request/response models
│   ├── AuthResponse.cs
│   ├── LoginRequest.cs
│   ├── RegisterRequest.cs
│   ├── CreateProductRequest.cs
│   ├── ProductResponse.cs
│   ├── PublicProductResponse.cs
│   ├── AddToCartRequest.cs
│   ├── CheckoutRequest.cs
│   ├── OrderResponse.cs
│   └── Category.cs
├── Services/
│   └── ShopApiClient.cs    # HTTP client wrapper for API calls
├── Utils/
│   └── TestLogger.cs       # Logging utility
└── Program.cs              # Main test orchestration
```

## API Endpoints Tested

### Authentication Endpoints
- `POST /api/auth/register` - User registration
- `POST /api/auth/login` - User login
- `POST /api/auth/logout` - User logout

### Product Endpoints
- `GET /api/product` - Get all products
- `GET /api/product/{id}` - Get product by ID
- `POST /api/product` - Create product (admin only)
- `DELETE /api/product/{id}` - Delete product (admin only)
- `GET /api/product/categories` - Get all categories

### Order/Cart Endpoints
- `GET /api/order/cart` - Get current cart
- `POST /api/order/cart/items` - Add item to cart
- `POST /api/order/checkout` - Complete checkout
- `GET /api/order` - Get user orders

## Customization

You can customize the test behavior by modifying:

### Number of Products
In `Program.cs`, change the loop in `AdminLoginAndProductUpload`:
```csharp
for (int i = 0; i < 50; i++)  // Change 50 to desired number
```

### Number of Cart Items
In `Program.cs`, change the loop in `UserShoppingFlow`:
```csharp
for (int i = 0; i < 5 && productIds.Count > 0; i++)  // Change 5 to desired number
```

### Product Stock Range
In `Program.cs`, change the random range:
```csharp
var stockQuantity = random.Next(0, 201);  // Change 201 to max stock + 1
```

### Product Names
Modify the `GenerateProductNames()` method to add or change product names.

## Troubleshooting

### "Failed to connect to API"
- Ensure the API is running
- Verify the base URL is correct
- Check if there are any firewall or SSL certificate issues

### "Admin login failed"
- Verify admin credentials are correct
- Ensure the admin user exists in the database
- Check if the admin user has the "Admin" role assigned

### "No categories found"
- Ensure the database has at least one product category
- The API requires categories before products can be created

### "Checkout failed - insufficient stock"
- This is expected if products with low/zero stock are randomly selected
- The test will log the error and continue

## Notes

- The test creates real data in the database
- Each test run creates a new user with a unique username
- Products created by admin tests remain in the database
- Consider running against a test database, not production
- The test automatically generates unique usernames using timestamps to avoid conflicts

## Future Enhancements

Potential improvements for future versions:
- Add tests for product update functionality
- Add tests for cart item removal
- Add tests for order cancellation
- Add performance metrics (response times)
- Add concurrent user testing
- Add validation for expected HTTP status codes
- Add cleanup functionality to remove test data
