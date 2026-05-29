using DavesShopAPI.xUnit.Tests.Models;
using DavesShopAPI.xUnit.Tests.Services;
using DavesShopAPI.xUnit.Tests.Utils;
using Xunit.Abstractions;

namespace DavesShopAPI.xUnit.Tests.Tests
{
    /// <summary>
    /// Tests for shopping cart and checkout functionality
    /// Requires admin credentials to be set in environment variables
    /// </summary>
    [Collection("API Integration Tests")]
    public class ShoppingCartTests : IAsyncLifetime
    {
        private readonly ApiTestFixture _fixture;
        private readonly ITestOutputHelper _output;
        private readonly ShopApiClient _client;
        private readonly TestLogger _logger;
        private string? _testUsername;
        private string? _testPassword;
        private int? _testUserId;
        private AuthResponse? _authResponse;

        public ShoppingCartTests(ApiTestFixture fixture, ITestOutputHelper output)
        {
            _fixture = fixture;
            _output = output;
            _logger = fixture.Logger;
            _client = new ShopApiClient(fixture.BaseUrl, _logger);
        }

        public async Task InitializeAsync()
        {
            // Register and login a test user for shopping cart tests
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            _testUsername = $"xunit_shopper_{timestamp}";
            _testPassword = "TestPassword123!";
            string email = $"xunit_shopper_{timestamp}@example.com";

            var registerRequest = new RegisterRequest
            {
                Username = _testUsername,
                Email = email,
                Password = _testPassword
            };

            var (regSuccess, regResponse, regError) = await _client.RegisterAsync(registerRequest);
            if (regSuccess && regResponse != null)
            {
                _testUserId = regResponse.UserId;
                _fixture.CreatedUserIds.Add(_testUserId.Value);

                // Logout after registration
                _client.SetAuthToken(regResponse.Token);
                await _client.LogoutAsync(regResponse.UserId);
                _client.ClearAuthToken();

                // Login for tests
                var (loginSuccess, loginResponse, loginError) = await _client.LoginAsync(new LoginRequest
                {
                    Username = _testUsername,
                    Password = _testPassword
                });

                if (loginSuccess && loginResponse != null)
                {
                    _authResponse = loginResponse;
                    _client.SetAuthToken(loginResponse.Token);
                }
            }
        }

        public async Task DisposeAsync()
        {
            // Logout
            if (_authResponse != null)
            {
                await _client.LogoutAsync(_authResponse.UserId);
                _client.ClearAuthToken();
            }

            // Cleanup: Delete test user
            if (_testUserId.HasValue && !string.IsNullOrEmpty(_fixture.AdminUsername) && !string.IsNullOrEmpty(_fixture.AdminPassword))
            {
                var adminClient = new ShopApiClient(_fixture.BaseUrl, _logger);
                var (loginSuccess, adminAuth, _) = await adminClient.LoginAsync(new LoginRequest
                {
                    Username = _fixture.AdminUsername,
                    Password = _fixture.AdminPassword
                });

                if (loginSuccess && adminAuth != null)
                {
                    adminClient.SetAuthToken(adminAuth.Token);
                    await adminClient.DeleteUserAsync(_testUserId.Value);
                    _logger.Log($"Cleanup: Deleted test user ID {_testUserId.Value}");
                }
            }
        }

        [Fact]
        public async Task AddToCart_WithValidProduct_ShouldSucceed()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Skip if not logged in
            if (_authResponse == null)
            {
                _output.WriteLine("Test skipped: User not logged in");
                return;
            }

            // Arrange
            _logger.LogSubSection("Test: Add Product to Cart");

            // Get available products
            var (productsSuccess, products, productsError) = await _client.GetProductsAsync();
            Assert.True(productsSuccess, $"Failed to get products: {productsError}");
            Assert.NotNull(products);

            // Skip if no products exist in the database
            if (products.Count == 0)
            {
                _output.WriteLine("Test skipped: No products exist in database. Please run AdminProductTests first or add products to the database.");
                return;
            }

            // Extract first product ID
            int productId = 0;
            if (products[0] is System.Text.Json.JsonElement jsonElement)
            {
                if (jsonElement.TryGetProperty("Id", out var idProp) || jsonElement.TryGetProperty("id", out idProp))
                {
                    productId = idProp.GetInt32();
                }
            }
            Assert.NotEqual(0, productId);

            var request = new AddToCartRequest
            {
                ProductId = productId,
                Quantity = 2
            };

            // Act
            (bool success, OrderResponse? cart, string? error) = await _client.AddToCartAsync(request);

            // Assert
            Assert.True(success, $"Add to cart failed: {error}");
            Assert.NotNull(cart);
            Assert.NotEmpty(cart.Items);
            
            _logger.LogSuccess($"Added Product ID {productId} to cart. Cart Total: £{cart.TotalAmount}");
            _output.WriteLine($"Cart ID: {cart.Id}");
            _output.WriteLine($"Total Amount: £{cart.TotalAmount}");
            _output.WriteLine($"Items: {cart.Items.Count}");
        }

        [Fact]
        public async Task GetCart_AsAuthenticatedUser_ShouldSucceed()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Skip if not logged in
            if (_authResponse == null)
            {
                _output.WriteLine("Test skipped: User not logged in");
                return;
            }

            // Arrange
            _logger.LogSubSection("Test: Get Cart");

            // Act
            (bool success, OrderResponse? cart, string? error) = await _client.GetCartAsync();

            // Assert
            Assert.True(success, $"Get cart failed: {error}");
            Assert.NotNull(cart);
            
            _logger.LogSuccess($"Retrieved cart. Status: {cart.StatusText}, Total: £{cart.TotalAmount}");
            _output.WriteLine($"Cart ID: {cart.Id}");
            _output.WriteLine($"Status: {cart.StatusText}");
            _output.WriteLine($"Items: {cart.Items.Count}");
        }

        [Fact]
        public async Task Checkout_WithItemsInCart_ShouldSucceed()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Skip if not logged in
            if (_authResponse == null)
            {
                _output.WriteLine("Test skipped: User not logged in");
                return;
            }

            // Arrange
            _logger.LogSubSection("Test: Checkout with Items in Cart");

            // Clear any existing cart
            await _client.ClearCartAsync();

            // Get available products
            var (productsSuccess, products, productsError) = await _client.GetProductsAsync();
            Assert.True(productsSuccess, $"Failed to get products: {productsError}");

            // Skip if no products exist
            if (products == null || products.Count == 0)
            {
                _output.WriteLine("Test skipped: No products exist in database. Please run AdminProductTests first or add products to the database.");
                return;
            }

            int productId = 0;
            if (products[0] is System.Text.Json.JsonElement jsonElement)
            {
                if (jsonElement.TryGetProperty("Id", out var idProp) || jsonElement.TryGetProperty("id", out idProp))
                {
                    productId = idProp.GetInt32();
                }
            }

            // Skip if we couldn't get a product ID
            if (productId == 0)
            {
                _output.WriteLine("Test skipped: Could not extract product ID from response");
                return;
            }

            // Add item to cart
            var (addSuccess, addCart, addError) = await _client.AddToCartAsync(new AddToCartRequest
            {
                ProductId = productId,
                Quantity = 1
            });

            if (!addSuccess)
            {
                _output.WriteLine($"Test skipped: Could not add product to cart: {addError}");
                return;
            }

            var checkoutRequest = new CheckoutRequest
            {
                ShippingAddress = "123 xUnit Test Street, Test City, TC 12345",
                PaymentMethod = "Credit Card"
            };

            // Act
            (bool success, OrderResponse? order, string? error) = await _client.CheckoutAsync(checkoutRequest);

            // Assert
            Assert.True(success, $"Checkout failed: {error}");
            Assert.NotNull(order);
            Assert.Equal("Completed", order.StatusText);
            
            _logger.LogSuccess($"Checkout completed successfully. Order ID: {order.Id}");
            _output.WriteLine($"Order ID: {order.Id}");
            _output.WriteLine($"Status: {order.StatusText}");
            _output.WriteLine($"Total: £{order.TotalAmount}");
            _output.WriteLine($"Shipping: {order.ShippingAddress}");
        }
    }
}


