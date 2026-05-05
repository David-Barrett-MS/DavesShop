# Test Project Summary

## Created Files

### Main Project
- **DavesShopAPI.Tests.csproj** - .NET 10.0 console application
- **Program.cs** - Main test orchestration and execution logic

### Models (DavesShopAPI.Tests/Models/)
- AuthResponse.cs
- LoginRequest.cs
- RegisterRequest.cs
- CreateProductRequest.cs
- ProductResponse.cs
- PublicProductResponse.cs
- AddToCartRequest.cs
- CheckoutRequest.cs
- OrderResponse.cs
- Category.cs

### Services (DavesShopAPI.Tests/Services/)
- **ShopApiClient.cs** - HTTP client wrapper for all API endpoints

### Utils (DavesShopAPI.Tests/Utils/)
- **TestLogger.cs** - Console and file logging utility

### Documentation
- **README.md** - Comprehensive documentation
- **QUICKSTART.md** - Quick start guide
- **appsettings.example.json** - Configuration template

## NuGet Packages
- System.Net.Http.Json 10.0.7
- System.Text.Json 10.0.7

## Test Execution Flow

### Step 1: Test Unauthenticated Access
Tests all endpoints without authentication to verify proper access control.

**Endpoints Tested:**
- ✓ GET /api/product
- ✓ GET /api/product/categories  
- ✗ POST /api/product (should fail)
- ✗ GET /api/order/cart (should fail)
- ✗ POST /api/order/cart/items (should fail)
- ✗ POST /api/order/checkout (should fail)

### Step 2: Admin Login and Product Upload
Prompts for admin credentials and uploads 50 sample products.

**Actions:**
1. Prompt for admin username/password
2. Login as administrator
3. Fetch product categories
4. Create 50 products with:
   - Random names from predefined list
   - Random prices ($1.00 - $300.00)
   - Random stock (0-200)
   - Random category assignments
5. Logout

**Endpoints Used:**
- POST /api/auth/login
- GET /api/product/categories
- POST /api/product (×50)
- POST /api/auth/logout

### Step 3: Register New User
Creates a new test user automatically.

**Actions:**
1. Generate unique username (testuser_YYYYMMDDHHMMSS)
2. Register with auto-generated credentials
3. Logout immediately

**Endpoints Used:**
- POST /api/auth/register
- POST /api/auth/logout

### Step 4: User Shopping Flow
Complete shopping experience from login to checkout.

**Actions:**
1. Login as new user
2. List all products
3. Select 5 random products
4. Add to cart with random quantities (1-5)
5. Display cart summary
6. Complete checkout
7. Logout

**Endpoints Used:**
- POST /api/auth/login
- GET /api/product
- POST /api/order/cart/items (×5)
- GET /api/order/cart
- POST /api/order/checkout
- POST /api/auth/logout

## Features

✓ **Comprehensive Coverage** - Tests all major API endpoints  
✓ **Authentication Testing** - Verifies JWT token handling  
✓ **Authorization Testing** - Checks role-based access control  
✓ **Error Handling** - Gracefully handles and logs errors  
✓ **Detailed Logging** - Console output + timestamped log file  
✓ **Real-World Scenarios** - Mimics actual user behavior  
✓ **Random Data Generation** - Creates varied test data  
✓ **Interactive Prompts** - Guides user through testing  

## Expected Results

### Successful Test Run
- All unauthenticated protected endpoints return 401 Unauthorized
- Admin login succeeds with valid credentials
- 50 products created successfully
- New user registered successfully
- Shopping cart operations succeed
- Checkout completes successfully
- All logout operations succeed

### Output Files
- Console output with colored indicators (✓ ✗ ⚠)
- Log file: `test_log_YYYYMMDD_HHMMSS.txt`

## Usage Tips

1. **Run against test database** - Tests create real data
2. **Have admin credentials ready** - Required for Step 2
3. **Ensure API is running** - Check base URL is accessible
4. **Review log files** - Saved for audit/debugging
5. **Customize as needed** - Modify constants in Program.cs

## Customization Points

In **Program.cs**, you can modify:
- Number of products to create (default: 50)
- Stock quantity range (default: 0-200)
- Number of cart items (default: 5)
- Product names list
- Shipping address
- Payment method

## Troubleshooting

Common issues and solutions:
- **Connection errors**: Verify API URL and ensure API is running
- **Login failures**: Check admin credentials and user roles
- **No categories**: Database needs at least one category
- **Stock errors**: Expected when selecting products with low stock

## Next Steps

To run the tests:
1. Navigate to `DavesShopAPI.Tests` folder
2. Run `dotnet run`
3. Follow the prompts
4. Review results in console and log file

For more details, see **README.md** or **QUICKSTART.md**.
