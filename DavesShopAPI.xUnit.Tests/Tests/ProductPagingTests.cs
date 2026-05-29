using DavesShopAPI.xUnit.Tests.Models;
using DavesShopAPI.xUnit.Tests.Services;
using DavesShopAPI.xUnit.Tests.Utils;
using Xunit.Abstractions;

namespace DavesShopAPI.xUnit.Tests.Tests
{
    /// <summary>
    /// Tests for product paging functionality
    /// </summary>
    [Collection("API Integration Tests")]
    public class ProductPagingTests
    {
        private readonly ApiTestFixture _fixture;
        private readonly ITestOutputHelper _output;
        private readonly ShopApiClient _client;
        private readonly TestLogger _logger;

        public ProductPagingTests(ApiTestFixture fixture, ITestOutputHelper output)
        {
            _fixture = fixture;
            _output = output;
            _logger = fixture.Logger;
            _client = new ShopApiClient(fixture.BaseUrl, _logger);
        }

        [Fact]
        public async Task GetProducts_WithDefaultPaging_ShouldReturnPagedResult()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: Get products with default paging (page 1, size 50)");

            // Act
            (bool success, PagedResult<PublicProductResponse>? products, string? error) = 
                await _client.GetProductsPagedAsync(1, 50);

            // Assert
            Assert.True(success, $"Request failed: {error}");
            Assert.NotNull(products);
            Assert.Equal(1, products.Page);
            Assert.Equal(50, products.PageSize);
            Assert.True(products.TotalCount >= 0);
            Assert.True(products.TotalPages >= 0);
            Assert.NotNull(products.Items);
            
            _logger.LogSuccess($"Successfully retrieved paged products (Page: {products.Page}, PageSize: {products.PageSize}, Total: {products.TotalCount})");
            _output.WriteLine($"Page {products.Page} of {products.TotalPages} ({products.Items.Count} items on this page, {products.TotalCount} total)");
        }

        [Fact]
        public async Task GetProducts_WithCustomPageSize_ShouldRespectPageSize()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: Get products with custom page size (10 items)");

            // Act
            (bool success, PagedResult<PublicProductResponse>? products, string? error) = 
                await _client.GetProductsPagedAsync(1, 10);

            // Assert
            Assert.True(success, $"Request failed: {error}");
            Assert.NotNull(products);
            Assert.Equal(1, products.Page);
            Assert.Equal(10, products.PageSize);
            Assert.True(products.Items.Count <= 10);
            
            _logger.LogSuccess($"Successfully retrieved products with custom page size (Found: {products.Items.Count})");
            _output.WriteLine($"Returned {products.Items.Count} items (requested page size: 10)");
        }

        [Fact]
        public async Task GetProducts_WithPage2_ShouldReturnSecondPage()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: Get second page of products");

            // Act
            (bool success, PagedResult<PublicProductResponse>? products, string? error) = 
                await _client.GetProductsPagedAsync(2, 10);

            // Assert
            Assert.True(success, $"Request failed: {error}");
            Assert.NotNull(products);
            Assert.Equal(2, products.Page);
            Assert.Equal(10, products.PageSize);
            
            _logger.LogSuccess($"Successfully retrieved page 2 (Found: {products.Items.Count} items)");
            _output.WriteLine($"Page 2 returned {products.Items.Count} items");
        }

        [Fact]
        public async Task GetProducts_WithMaxPageSize_ShouldSucceed()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: Get products with maximum page size (1000)");

            // Act
            (bool success, PagedResult<PublicProductResponse>? products, string? error) = 
                await _client.GetProductsPagedAsync(1, 1000);

            // Assert
            Assert.True(success, $"Request failed: {error}");
            Assert.NotNull(products);
            Assert.Equal(1, products.Page);
            Assert.Equal(1000, products.PageSize);
            Assert.True(products.Items.Count <= 1000);
            
            _logger.LogSuccess($"Successfully retrieved products with max page size (Found: {products.Items.Count})");
            _output.WriteLine($"Returned {products.Items.Count} items (max page size: 1000)");
        }

        [Fact]
        public async Task GetProducts_WithPageSizeOver1000_ShouldReturnBadRequest()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: Get products with page size over 1000 (should fail)");

            // Act
            (bool success, PagedResult<PublicProductResponse>? products, string? error) = 
                await _client.GetProductsPagedAsync(1, 1001);

            // Assert
            Assert.False(success, "Request should have failed with page size > 1000");
            Assert.NotNull(error);
            Assert.Contains("400", error); // Bad Request
            
            _logger.LogSuccess("Correctly rejected page size over 1000");
            _output.WriteLine($"Request correctly rejected: {error}");
        }

        [Fact]
        public async Task GetProducts_VerifyPaginationMetadata_ShouldBeAccurate()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: Verify pagination metadata is accurate");

            // Act - Get first page
            (bool success1, PagedResult<PublicProductResponse>? page1, string? error1) = 
                await _client.GetProductsPagedAsync(1, 5);

            // Assert first page
            Assert.True(success1, $"First page request failed: {error1}");
            Assert.NotNull(page1);
            Assert.False(page1.HasPreviousPage);
            
            // Only test next page if there are enough items
            if (page1.TotalCount > 5)
            {
                Assert.True(page1.HasNextPage);
                
                // Act - Get second page
                (bool success2, PagedResult<PublicProductResponse>? page2, string? error2) = 
                    await _client.GetProductsPagedAsync(2, 5);

                // Assert second page
                Assert.True(success2, $"Second page request failed: {error2}");
                Assert.NotNull(page2);
                Assert.True(page2.HasPreviousPage);
                
                _logger.LogSuccess("Pagination metadata is accurate");
                _output.WriteLine($"Verified HasPreviousPage and HasNextPage flags");
            }
            else
            {
                Assert.False(page1.HasNextPage);
                _logger.LogSuccess("Pagination metadata is accurate (single page scenario)");
                _output.WriteLine($"Only one page of results available");
            }
        }

        [Fact]
        public async Task SearchProducts_WithPaging_ShouldReturnPagedResults()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: Search products with paging");
            string searchText = "test";

            // Act
            (bool success, PagedResult<PublicProductResponse>? products, string? error) = 
                await _client.SearchProductsPagedAsync(searchText, 1, 10);

            // Assert
            Assert.True(success, $"Search with paging failed: {error}");
            Assert.NotNull(products);
            Assert.Equal(1, products.Page);
            Assert.Equal(10, products.PageSize);
            Assert.NotNull(products.Items);
            Assert.True(products.Items.Count <= 10);
            
            _logger.LogSuccess($"Successfully searched with paging (Found: {products.TotalCount} total, {products.Items.Count} on page)");
            _output.WriteLine($"Search returned {products.TotalCount} total matches, showing {products.Items.Count} on page 1");
        }

        [Fact]
        public async Task SearchProducts_WithPagingAndNoResults_ShouldReturnEmptyPage()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: Search products with paging (no results)");
            string searchText = "nonexistentproduct12345xyz";

            // Act
            (bool success, PagedResult<PublicProductResponse>? products, string? error) = 
                await _client.SearchProductsPagedAsync(searchText, 1, 10);

            // Assert
            Assert.True(success, $"Search with paging failed: {error}");
            Assert.NotNull(products);
            Assert.Equal(1, products.Page);
            Assert.Equal(10, products.PageSize);
            Assert.Equal(0, products.TotalCount);
            Assert.Equal(0, products.TotalPages);
            Assert.Empty(products.Items);
            
            _logger.LogSuccess("Search with paging correctly returned empty results");
            _output.WriteLine($"No results found for '{searchText}' (as expected)");
        }
    }
}
