using DavesShopAPI.xUnit.Tests.Models;
using DavesShopAPI.xUnit.Tests.Services;
using DavesShopAPI.xUnit.Tests.Utils;
using Xunit.Abstractions;

namespace DavesShopAPI.xUnit.Tests.Tests
{
    /// <summary>
    /// Tests for unauthenticated access to API endpoints
    /// </summary>
    [Collection("API Integration Tests")]
    public class UnauthenticatedAccessTests
    {
        private readonly ApiTestFixture _fixture;
        private readonly ITestOutputHelper _output;
        private readonly ShopApiClient _client;
        private readonly TestLogger _logger;

        public UnauthenticatedAccessTests(ApiTestFixture fixture, ITestOutputHelper output)
        {
            _fixture = fixture;
            _output = output;
            _logger = fixture.Logger;
            _client = new ShopApiClient(fixture.BaseUrl, _logger);
        }

        [Fact]
        public async Task GetProducts_WithoutAuth_ShouldSucceed()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: GET /api/product (unauthenticated)");

            // Act
            (bool success, List<dynamic>? products, string? error) = await _client.GetProductsAsync();

            // Assert
            Assert.True(success, $"Expected success but got error: {error}");
            _logger.LogSuccess($"Successfully retrieved products without authentication (Count: {products?.Count ?? 0})");
            _output.WriteLine($"Products retrieved: {products?.Count ?? 0}");
        }

        [Fact]
        public async Task GetCategories_WithoutAuth_ShouldSucceed()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: GET /api/product/categories (unauthenticated)");

            // Act
            (bool success, List<Category>? categories, string? error) = await _client.GetCategoriesAsync();

            // Assert
            Assert.True(success, $"Expected success but got error: {error}");
            _logger.LogSuccess($"Successfully retrieved categories without authentication (Count: {categories?.Count ?? 0})");
            _output.WriteLine($"Categories retrieved: {categories?.Count ?? 0}");
        }

        [Fact]
        public async Task CreateProduct_WithoutAuth_ShouldFail()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: POST /api/product (unauthenticated)");
            var request = new CreateProductRequest
            {
                Name = "Test Product",
                Price = 10.99m,
                StockQuantity = 10,
                CategoryId = 1
            };

            // Act
            (bool success, dynamic? product, string? error) = await _client.CreateProductAsync(request);

            // Assert
            Assert.False(success, "Product creation should fail without authentication");
            _logger.LogSuccess($"Product creation correctly blocked without authentication: {error}");
            _output.WriteLine($"Error received: {error}");
        }

        [Fact]
        public async Task GetCart_WithoutAuth_ShouldFail()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: GET /api/order/cart (unauthenticated)");

            // Act
            (bool success, OrderResponse? cart, string? error) = await _client.GetCartAsync();

            // Assert
            Assert.False(success, "Cart access should fail without authentication");
            _logger.LogSuccess($"Cart access correctly blocked without authentication: {error}");
            _output.WriteLine($"Error received: {error}");
        }

        [Fact]
        public async Task AddToCart_WithoutAuth_ShouldFail()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: POST /api/order/cart/items (unauthenticated)");
            var request = new AddToCartRequest
            {
                ProductId = 1,
                Quantity = 1
            };

            // Act
            (bool success, OrderResponse? cart, string? error) = await _client.AddToCartAsync(request);

            // Assert
            Assert.False(success, "Add to cart should fail without authentication");
            _logger.LogSuccess($"Add to cart correctly blocked without authentication: {error}");
            _output.WriteLine($"Error received: {error}");
        }

        [Fact]
        public async Task Checkout_WithoutAuth_ShouldFail()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: POST /api/order/checkout (unauthenticated)");
            var request = new CheckoutRequest
            {
                ShippingAddress = "123 Test St",
                PaymentMethod = "Credit Card"
            };

            // Act
            (bool success, OrderResponse? order, string? error) = await _client.CheckoutAsync(request);

            // Assert
            Assert.False(success, "Checkout should fail without authentication");
            _logger.LogSuccess($"Checkout correctly blocked without authentication: {error}");
            _output.WriteLine($"Error received: {error}");
        }
    }
}


