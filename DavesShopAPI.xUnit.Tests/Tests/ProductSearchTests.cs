using DavesShopAPI.xUnit.Tests.Models;
using DavesShopAPI.xUnit.Tests.Services;
using DavesShopAPI.xUnit.Tests.Utils;
using Xunit.Abstractions;

namespace DavesShopAPI.xUnit.Tests.Tests
{
    /// <summary>
    /// Tests for product search functionality
    /// </summary>
    [Collection("API Integration Tests")]
    public class ProductSearchTests
    {
        private readonly ApiTestFixture _fixture;
        private readonly ITestOutputHelper _output;
        private readonly ShopApiClient _client;
        private readonly TestLogger _logger;

        public ProductSearchTests(ApiTestFixture fixture, ITestOutputHelper output)
        {
            _fixture = fixture;
            _output = output;
            _logger = fixture.Logger;
            _client = new ShopApiClient(fixture.BaseUrl, _logger);
        }

        [Fact]
        public async Task SearchProducts_WithValidText_ShouldReturnResults()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: Search products with text 'test'");
            string searchText = "test";

            // Act
            (bool success, List<PublicProductResponse>? products, string? error) = 
                await _client.SearchProductsAsync(searchText);

            // Assert
            Assert.True(success, $"Search failed: {error}");
            Assert.NotNull(products);
            _logger.LogSuccess($"Successfully searched products (Found: {products.Count})");
            _output.WriteLine($"Found {products.Count} products matching '{searchText}'");
        }

        [Fact]
        public async Task SearchProducts_WithPartialMatch_ShouldReturnResults()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: Search products with partial text");
            string searchText = "lap";

            // Act
            (bool success, List<PublicProductResponse>? products, string? error) = 
                await _client.SearchProductsAsync(searchText);

            // Assert
            Assert.True(success, $"Partial search failed: {error}");
            Assert.NotNull(products);
            _logger.LogSuccess($"Successfully searched with partial text (Found: {products.Count})");

            if (products.Count > 0)
            {
                foreach (var product in products)
                {
                    _output.WriteLine($"  - {product.Name}: {product.Description}");
                }
            }
        }

        [Fact]
        public async Task SearchProducts_WithNoMatches_ShouldReturnEmptyList()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: Search products with text that returns no results");
            string searchText = "nonexistentproduct12345";

            // Act
            (bool success, List<PublicProductResponse>? products, string? error) = 
                await _client.SearchProductsAsync(searchText);

            // Assert
            Assert.True(success, $"Search failed: {error}");
            Assert.NotNull(products);
            Assert.Empty(products);
            _logger.LogSuccess("Search correctly returned empty results for non-matching text");
            _output.WriteLine($"No products found for '{searchText}' (as expected)");
        }
    }
}


