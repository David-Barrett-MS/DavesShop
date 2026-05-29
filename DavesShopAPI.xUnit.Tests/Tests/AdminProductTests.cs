using DavesShopAPI.xUnit.Tests.Models;
using DavesShopAPI.xUnit.Tests.Services;
using DavesShopAPI.xUnit.Tests.Utils;
using Xunit.Abstractions;

namespace DavesShopAPI.xUnit.Tests.Tests
{
    /// <summary>
    /// Tests for admin product management functionality
    /// Requires admin credentials to be set in environment variables
    /// </summary>
    [Collection("API Integration Tests")]
    public class AdminProductTests : IAsyncLifetime
    {
        private readonly ApiTestFixture _fixture;
        private readonly ITestOutputHelper _output;
        private readonly ShopApiClient _client;
        private readonly TestLogger _logger;
        private AuthResponse? _adminAuth;
        private readonly List<int> _createdProductIds = new List<int>();
        private readonly List<int> _createdCategoryIds = new List<int>();

        public AdminProductTests(ApiTestFixture fixture, ITestOutputHelper output)
        {
            _fixture = fixture;
            _output = output;
            _logger = fixture.Logger;
            _client = new ShopApiClient(fixture.BaseUrl, _logger);
        }

        public async Task InitializeAsync()
        {
            // Login as admin
            if (!string.IsNullOrEmpty(_fixture.AdminUsername) && !string.IsNullOrEmpty(_fixture.AdminPassword))
            {
                var (success, authResponse, error) = await _client.LoginAsync(new LoginRequest
                {
                    Username = _fixture.AdminUsername,
                    Password = _fixture.AdminPassword
                });

                if (success && authResponse != null)
                {
                    _adminAuth = authResponse;
                    _client.SetAuthToken(authResponse.Token);
                }
                else
                {
                    _output.WriteLine($"Admin login failed: {error}");
                }
            }
            else
            {
                _output.WriteLine("Admin credentials not configured. Set ADMIN_USERNAME and ADMIN_PASSWORD environment variables.");
            }
        }

        public async Task DisposeAsync()
        {
            // Cleanup created products
            foreach (var productId in _createdProductIds)
            {
                await _client.DeleteProductAsync(productId);
                _logger.Log($"Cleanup: Deleted product ID {productId}");
            }

            // Cleanup created categories
            foreach (var categoryId in _createdCategoryIds)
            {
                await _client.DeleteCategoryAsync(categoryId);
                _logger.Log($"Cleanup: Deleted category ID {categoryId}");
            }

            // Logout
            if (_adminAuth != null)
            {
                await _client.LogoutAsync(_adminAuth.UserId);
            }
        }

        [Fact]
        public async Task CreateProduct_AsAdmin_ShouldSucceed()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Skip if not logged in as admin
            if (_adminAuth == null)
            {
                _output.WriteLine("Test skipped: Admin not logged in");
                return;
            }

            // Arrange
            _logger.LogSubSection("Test: Create Product as Admin");

            // Get categories first
            var (catSuccess, categories, catError) = await _client.GetCategoriesAsync();
            Assert.True(catSuccess, $"Failed to get categories: {catError}");
            Assert.NotNull(categories);
            Assert.NotEmpty(categories);

            var request = new CreateProductRequest
            {
                Name = $"xUnit Test Product {DateTime.Now:yyyyMMddHHmmss}",
                Description = "Created by xUnit test",
                Price = 99.99m,
                StockQuantity = 50,
                CategoryId = categories[0].Id,
                ImageUrl = "https://via.placeholder.com/300"
            };

            // Act
            (bool success, dynamic? product, string? error) = await _client.CreateProductAsync(request);

            // Assert
            Assert.True(success, $"Product creation failed: {error}");
            Assert.NotNull(product);
            
            int productId = product.Id;
            _createdProductIds.Add(productId);
            _fixture.CreatedProductIds.Add(productId);

            _logger.LogSuccess($"Product created successfully. ID: {productId}");
            _output.WriteLine($"Product ID: {productId}");
            _output.WriteLine($"Product Name: {product.Name}");
            _output.WriteLine($"Price: £{product.Price}");
        }

        [Fact]
        public async Task UpdateProduct_AsAdmin_ShouldSucceed()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Skip if not logged in as admin
            if (_adminAuth == null)
            {
                _output.WriteLine("Test skipped: Admin not logged in");
                return;
            }

            // Arrange - Create a product first
            _logger.LogSubSection("Test: Update Product as Admin");
            
            var (catSuccess, categories, _) = await _client.GetCategoriesAsync();
            Assert.NotNull(categories);
            Assert.NotEmpty(categories);

            var createRequest = new CreateProductRequest
            {
                Name = $"Product to Update {DateTime.Now:yyyyMMddHHmmss}",
                Price = 50.00m,
                StockQuantity = 10,
                CategoryId = categories[0].Id
            };

            var (createSuccess, createdProduct, createError) = await _client.CreateProductAsync(createRequest);
            Assert.True(createSuccess, $"Failed to create product: {createError}");
            
            int productId = createdProduct.Id;
            _createdProductIds.Add(productId);

            // Act - Update the product
            var updateRequest = new UpdateProductRequest
            {
                Name = $"UPDATED - {createRequest.Name}",
                Price = 75.00m,
                StockQuantity = 25
            };

            (bool success, ProductResponse? updatedProduct, string? error) = 
                await _client.UpdateProductAsync(productId, updateRequest);

            // Assert
            Assert.True(success, $"Product update failed: {error}");
            Assert.NotNull(updatedProduct);
            Assert.Equal(updateRequest.Name, updatedProduct.Name);
            Assert.Equal(updateRequest.Price, updatedProduct.Price);
            Assert.Equal(updateRequest.StockQuantity, updatedProduct.StockQuantity);

            _logger.LogSuccess($"Product updated successfully. ID: {productId}");
            _output.WriteLine($"Updated Name: {updatedProduct.Name}");
            _output.WriteLine($"Updated Price: £{updatedProduct.Price}");
        }

        [Fact]
        public async Task DeleteProduct_AsAdmin_ShouldSucceed()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Skip if not logged in as admin
            if (_adminAuth == null)
            {
                _output.WriteLine("Test skipped: Admin not logged in");
                return;
            }

            // Arrange - Create a product first
            _logger.LogSubSection("Test: Delete Product as Admin");
            
            var (catSuccess, categories, _) = await _client.GetCategoriesAsync();
            Assert.NotNull(categories);
            Assert.NotEmpty(categories);

            var createRequest = new CreateProductRequest
            {
                Name = $"Product to Delete {DateTime.Now:yyyyMMddHHmmss}",
                Price = 25.00m,
                StockQuantity = 5,
                CategoryId = categories[0].Id
            };

            var (createSuccess, createdProduct, createError) = await _client.CreateProductAsync(createRequest);
            Assert.True(createSuccess, $"Failed to create product: {createError}");
            
            int productId = createdProduct.Id;

            // Act - Delete the product
            (bool success, string? error) = await _client.DeleteProductAsync(productId);

            // Assert
            Assert.True(success, $"Product deletion failed: {error}");
            _logger.LogSuccess($"Product deleted successfully. ID: {productId}");
            _output.WriteLine($"Deleted Product ID: {productId}");
        }

        [Fact]
        public async Task GetProductById_AsAdmin_ShouldReturnFullDetails()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Skip if not logged in as admin
            if (_adminAuth == null)
            {
                _output.WriteLine("Test skipped: Admin not logged in");
                return;
            }

            // Arrange - Create a product first
            _logger.LogSubSection("Test: Get Product by ID as Admin");
            
            var (catSuccess, categories, _) = await _client.GetCategoriesAsync();
            Assert.NotNull(categories);

            var createRequest = new CreateProductRequest
            {
                Name = $"Product for Retrieval {DateTime.Now:yyyyMMddHHmmss}",
                Price = 100.00m,
                StockQuantity = 15,
                CategoryId = categories![0].Id
            };

            var (createSuccess, createdProduct, _) = await _client.CreateProductAsync(createRequest);
            Assert.True(createSuccess);
            
            int productId = createdProduct.Id;
            _createdProductIds.Add(productId);

            // Act
            (bool success, ProductResponse? product, string? error) = 
                await _client.GetProductAdminAsync(productId);

            // Assert
            Assert.True(success, $"Failed to get product: {error}");
            Assert.NotNull(product);
            Assert.Equal(productId, product.Id);
            Assert.Equal(createRequest.Name, product.Name);
            Assert.Equal(createRequest.Price, product.Price);
            Assert.Equal(createRequest.StockQuantity, product.StockQuantity);

            _logger.LogSuccess($"Retrieved product: {product.Name}");
            _output.WriteLine($"Product ID: {product.Id}");
            _output.WriteLine($"Name: {product.Name}");
            _output.WriteLine($"Price: £{product.Price}");
            _output.WriteLine($"Stock: {product.StockQuantity}");
        }

        [Fact]
        public async Task CreateCategory_AsAdmin_ShouldSucceed()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Skip if not logged in as admin
            if (_adminAuth == null)
            {
                _output.WriteLine("Test skipped: Admin not logged in");
                return;
            }

            // Arrange
            _logger.LogSubSection("Test: Create Category as Admin");
            
            var request = new CreateCategoryRequest
            {
                Name = $"xUnit Test Category {DateTime.Now:yyyyMMddHHmmss}",
                Description = "Created by xUnit test"
            };

            // Act
            (bool success, Category? category, string? error) = await _client.CreateCategoryAsync(request);

            // Assert
            Assert.True(success, $"Category creation failed: {error}");
            Assert.NotNull(category);
            Assert.Equal(request.Name, category.Name);
            
            _createdCategoryIds.Add(category.Id);
            _fixture.CreatedCategoryIds.Add(category.Id);

            _logger.LogSuccess($"Category created successfully. ID: {category.Id}");
            _output.WriteLine($"Category ID: {category.Id}");
            _output.WriteLine($"Category Name: {category.Name}");
        }
    }
}


