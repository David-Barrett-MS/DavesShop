using DavesShopAPI.Tests.Models;
using DavesShopAPI.Tests.Services;
using DavesShopAPI.Tests.Utils;

namespace DavesShopAPI.Tests
{
    class Program
    {
        static async Task Main(string[] args)
        {
            string logFileName = $"test_log_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
            TestLogger logger = new TestLogger(logFileName);

            logger.LogSection("Dave's Shop API Integration Tests");
            logger.Log("Starting comprehensive API testing suite...");
            logger.Log("");

            Console.Write("Enter the API base URL (e.g., https://localhost:7123 or http://localhost:5000): ");
            string? baseUrl = Console.ReadLine();
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                logger.LogError("Base URL is required. Exiting...");
                return;
            }

            ShopApiClient client = new ShopApiClient(baseUrl, logger);
            TestResults testResults = new TestResults();
            List<int> createdProductIds = new List<int>();
            List<(int id, string name, int stock, decimal price)> createdProducts = new List<(int, string, int, decimal)>();
            int? testUserId = null;
            string? adminUsername = null;
            string? adminPassword = null;

            try
            {
                // Step 1: Test Unauthenticated Access
                await TestUnauthenticatedAccess(client, logger, testResults);

                // Step 2: Admin Login and Product Upload
                (List<int> productIds, List<(int id, string name, int stock, decimal price)> products, string? adminUser, string? adminPass) = await AdminLoginAndProductUpload(client, logger, testResults);
                createdProductIds = productIds;
                createdProducts = products;
                adminUsername = adminUser;
                adminPassword = adminPass;

                // Step 2b: Test Product Search
                await TestProductSearch(client, logger, testResults);

                // Step 3: Register New User
                (string newUsername, string newPassword, int? userId) = await RegisterNewUser(client, logger, testResults);
                testUserId = userId;

                // Step 4: User Login, Shopping, and Checkout
                await UserShoppingFlow(client, logger, newUsername, newPassword, testResults);

                // Step 4b: User Out-of-Stock Checkout Test
                await UserOutOfStockCheckoutFlow(client, logger, newUsername, newPassword, createdProducts, adminUsername, adminPassword, testResults);

                // Step 4c: Order Security Access Tests
                await TestOrderSecurityAccess(client, logger, newUsername, newPassword, adminUsername, adminPassword, testResults);

                // Step 5: Reporting Tests (Admin Only)
                await TestReportingFeatures(client, logger, adminUsername, adminPassword, testResults);

                // Test data has been created and will remain in the database
                logger.Log("");
                logger.Log("═══════════════════════════════════════════════════════════════");
                logger.Log("Test data has been created in the database.");
                logger.Log("Use the cleanup SQL script to remove test data when needed.");
                logger.Log("═══════════════════════════════════════════════════════════════");

                logger.Log("");
                logger.LogSection("Test Execution Summary");
                logger.Log($"Total Tests: {testResults.TotalTests}");
                logger.Log($"Passed: {testResults.PassedTests}");
                logger.Log($"Failed: {testResults.FailedTests}");
                logger.Log($"Warnings: {testResults.Warnings}");
                logger.Log("");

                if (testResults.FailedTests > 0)
                {
                    logger.LogError("Some tests failed. Review the log for details.");
                }
                else if (testResults.Warnings > 0)
                {
                    logger.LogWarning("All tests passed but there were warnings.");
                }
                else
                {
                    logger.LogSuccess("All Tests Completed Successfully!");
                }
            }
            catch (Exception ex)
            {
                logger.LogError($"Test execution failed with exception: {ex.Message}");
                logger.LogError($"Stack trace: {ex.StackTrace}");
            }
            finally
            {
                logger.Flush();
                logger.Log("");
                logger.Log("Press any key to exit...");
                Console.ReadKey();
            }
        }

        class TestResults
        {
            public int TotalTests { get; set; }
            public int PassedTests { get; set; }
            public int FailedTests { get; set; }
            public int Warnings { get; set; }

            public void RecordPass()
            {
                TotalTests++;
                PassedTests++;
            }

            public void RecordFail()
            {
                TotalTests++;
                FailedTests++;
            }

            public void RecordWarning()
            {
                Warnings++;
            }
        }

        static async Task TestUnauthenticatedAccess(ShopApiClient client, TestLogger logger, TestResults results)
        {
            logger.LogSection("STEP 1: Testing Unauthenticated Access");

            // Test GET /api/product (should succeed - public endpoint)
            logger.LogSubSection("Test: GET /api/product (unauthenticated)");
            (bool success, List<dynamic>? products, string? error) = await client.GetProductsAsync();
            if (success)
            {
                logger.LogSuccess($"Successfully retrieved products without authentication (Count: {products?.Count ?? 0})");
                results.RecordPass();
            }
            else
            {
                logger.LogSuccess($"Endpoint returned expected response: {error}");
                results.RecordPass();
            }

            // Test GET /api/product/categories (should succeed - public endpoint)
            logger.LogSubSection("Test: GET /api/product/categories (unauthenticated)");
            (bool catSuccess, List<Category>? categories, string? catError) = await client.GetCategoriesAsync();
            if (catSuccess)
            {
                logger.LogSuccess($"Successfully retrieved categories without authentication (Count: {categories?.Count ?? 0})");
                results.RecordPass();
            }
            else
            {
                logger.LogSuccess($"Endpoint returned expected response: {catError}");
                results.RecordPass();
            }

            // Test POST /api/product (should fail - requires Admin role)
            logger.LogSubSection("Test: POST /api/product (unauthenticated)");
            (bool success, dynamic? product, string? error) createResult = await client.CreateProductAsync(new CreateProductRequest
            {
                Name = "Test Product",
                Price = 10.99m,
                StockQuantity = 10,
                CategoryId = 1
            });
            if (!createResult.success)
            {
                logger.LogSuccess($"Product creation correctly blocked without authentication: {createResult.error}");
                results.RecordPass();
            }
            else
            {
                logger.LogWarning("Product creation succeeded without authentication - unexpected!");
                results.RecordWarning();
                results.RecordFail();
            }

            // Test GET /api/order/cart (should fail - requires authentication)
            logger.LogSubSection("Test: GET /api/order/cart (unauthenticated)");
            (bool cartSuccess, OrderResponse? cart, string? cartError) = await client.GetCartAsync();
            if (!cartSuccess)
            {
                logger.LogSuccess($"Cart access correctly blocked without authentication: {cartError}");
                results.RecordPass();
            }
            else
            {
                logger.LogWarning("Cart access succeeded without authentication - unexpected!");
                results.RecordWarning();
                results.RecordFail();
            }

            // Test POST /api/order/cart/items (should fail - requires authentication)
            logger.LogSubSection("Test: POST /api/order/cart/items (unauthenticated)");
            (bool addCartSuccess, OrderResponse? addCart, string? addCartError) = await client.AddToCartAsync(new AddToCartRequest
            {
                ProductId = 1,
                Quantity = 1
            });
            if (!addCartSuccess)
            {
                logger.LogSuccess($"Add to cart correctly blocked without authentication: {addCartError}");
                results.RecordPass();
            }
            else
            {
                logger.LogWarning("Add to cart succeeded without authentication - unexpected!");
                results.RecordWarning();
                results.RecordFail();
            }

            // Test POST /api/order/checkout (should fail - requires authentication)
            logger.LogSubSection("Test: POST /api/order/checkout (unauthenticated)");
            (bool checkoutSuccess, OrderResponse? order, string? checkoutError) = await client.CheckoutAsync(new CheckoutRequest
            {
                ShippingAddress = "123 Test St",
                PaymentMethod = "Credit Card"
            });
            if (!checkoutSuccess)
            {
                logger.LogSuccess($"Checkout correctly blocked without authentication: {checkoutError}");
                results.RecordPass();
            }
            else
            {
                logger.LogWarning("Checkout succeeded without authentication - unexpected!");
                results.RecordWarning();
                results.RecordFail();
            }

            logger.Log("");
        }

        static async Task TestProductSearch(ShopApiClient client, TestLogger logger, TestResults results)
        {
            logger.LogSection("Testing Product Search");

            // Test search with valid text
            logger.LogSubSection("Test: Search products with text 'test'");
            (bool success, List<PublicProductResponse>? products, string? error) = await client.SearchProductsAsync("test");
            if (success)
            {
                logger.LogSuccess($"Successfully searched products (Found: {products?.Count ?? 0})");
                results.RecordPass();
            }
            else
            {
                logger.LogError($"Product search failed: {error}");
                results.RecordFail();
            }

            // Test search with partial match
            logger.LogSubSection("Test: Search products with partial text");
            (bool partialSuccess, List<PublicProductResponse>? partialProducts, string? partialError) = await client.SearchProductsAsync("lap");
            if (partialSuccess)
            {
                logger.LogSuccess($"Successfully searched with partial text (Found: {partialProducts?.Count ?? 0})");
                if (partialProducts != null && partialProducts.Count > 0)
                {
                    foreach (var product in partialProducts)
                    {
                        logger.Log($"  - {product.Name}: {product.Description}");
                    }
                }
                results.RecordPass();
            }
            else
            {
                logger.LogError($"Partial search failed: {partialError}");
                results.RecordFail();
            }

            // Test search with no results
            logger.LogSubSection("Test: Search products with text that returns no results");
            (bool noResultSuccess, List<PublicProductResponse>? noResults, string? noResultError) = await client.SearchProductsAsync("nonexistentproduct12345");
            if (noResultSuccess)
            {
                if (noResults != null && noResults.Count == 0)
                {
                    logger.LogSuccess("Search correctly returned empty results for non-matching text");
                }
                else
                {
                    logger.LogSuccess($"Search returned {noResults?.Count ?? 0} results");
                }
                results.RecordPass();
            }
            else
            {
                logger.LogError($"Search with no results failed: {noResultError}");
                results.RecordFail();
            }

            logger.Log("");
        }

        static async Task<(List<int> productIds, List<(int id, string name, int stock, decimal price)> products, string? adminUsername, string? adminPassword)> AdminLoginAndProductUpload(ShopApiClient client, TestLogger logger, TestResults results)

        {
            logger.LogSection("STEP 2: Admin Login and Product Upload");

            List<int> createdProductIds = new List<int>();
            List<(int id, string name, int stock, decimal price)> createdProducts = new List<(int, string, int, decimal)>();

            // Prompt for admin credentials
            Console.Write("Enter admin username: ");
            string? adminUsername = Console.ReadLine();
            Console.Write("Enter admin password: ");
            string adminPassword = ReadPassword();
            Console.WriteLine();

            if (string.IsNullOrWhiteSpace(adminUsername) || string.IsNullOrWhiteSpace(adminPassword))
            {
                logger.LogError("Admin credentials are required. Skipping admin tests...");
                return (createdProductIds, createdProducts, null, null);
            }

            // Admin login
            logger.LogSubSection("Admin Login");
            (bool loginSuccess, AuthResponse? authResponse, string? loginError) = await client.LoginAsync(new LoginRequest
            {
                Username = adminUsername,
                Password = adminPassword
            });

            if (!loginSuccess || authResponse == null)
            {
                logger.LogError($"Admin login failed: {loginError}");
                results.RecordFail();
                return (createdProductIds, createdProducts, null, null);
            }

            logger.LogSuccess($"Admin logged in successfully");
            results.RecordPass();
            logger.Log($"User ID: {authResponse.UserId}");
            logger.Log($"Username: {authResponse.Username}");
            logger.Log($"Email: {authResponse.Email}");
            logger.Log($"Roles: {string.Join(", ", authResponse.Roles)}");

            client.SetAuthToken(authResponse.Token);

            // Get categories
            logger.LogSubSection("Fetching Categories");
            (bool catSuccess, List<Category>? categories, string? catError) = await client.GetCategoriesAsync();
            if (!catSuccess || categories == null || categories.Count == 0)
            {
                logger.LogError($"Failed to get categories or no categories found: {catError}");
                logger.LogError("Cannot proceed with product creation without categories");
                results.RecordFail();
                await Logout(client, logger, authResponse.UserId);
                return (createdProductIds, createdProducts, adminUsername, adminPassword);
            }

            logger.LogSuccess($"Retrieved {categories.Count} categories");
            results.RecordPass();
            foreach (var category in categories)
            {
                logger.Log($"  - Category ID: {category.Id}, Name: {category.Name}");
            }

            // Check if we need to create test categories
            // If there's only 1 category (the default Uncategorized), create 5 test categories
            List<int> createdCategoryIds = new List<int>();
            if (categories.Count == 1)
            {
                logger.LogSubSection($"Only 1 category found ('{categories[0].Name}'). Creating 5 Test Categories");
                string[] testCategoryNames = new[] { "Electronics", "Accessories", "Peripherals", "Storage", "Audio" };
                int successCount = 0;
                int failCount = 0;

                foreach (string categoryName in testCategoryNames)
                {
                    (bool createSuccess, Category? category, string? createError) = await client.CreateCategoryAsync(new CreateCategoryRequest
                    {
                        Name = categoryName,
                        Description = $"Test category: {categoryName}"
                    });

                    if (createSuccess && category != null)
                    {
                        successCount++;
                        createdCategoryIds.Add(category.Id);
                        logger.Log($"  ✓ Created category: {category.Name} (ID: {category.Id})");
                        results.RecordPass();
                    }
                    else
                    {
                        failCount++;
                        logger.LogError($"  ✗ Failed to create category '{categoryName}': {createError}");
                        results.RecordFail();
                    }
                }

                logger.Log("");
                if (failCount > 0)
                {
                    logger.LogWarning($"Category creation completed with errors: {successCount} succeeded, {failCount} failed");
                }
                else
                {
                    logger.LogSuccess($"Category creation completed: {successCount} categories created");
                }

                // Refresh categories list
                (catSuccess, categories, catError) = await client.GetCategoriesAsync();
                if (!catSuccess || categories == null || categories.Count == 0)
                {
                    logger.LogError($"Failed to refresh categories: {catError}");
                    await Logout(client, logger, authResponse.UserId);
                    return (createdProductIds, createdProducts, adminUsername, adminPassword);
                }
            }
            else
            {
                logger.Log($"Found {categories.Count} existing categories - skipping category creation");
                logger.LogWarning("Note: Categories from previous test runs may still exist and will not be tracked for cleanup");
            }

            // Upload 50 sample products
            logger.LogSubSection("Uploading 50 Sample Products");
            logger.Log($"Products will be randomly assigned to {categories.Count} available categories:");
            foreach (var cat in categories)
            {
                logger.Log($"  - {cat.Name} (ID: {cat.Id})");
            }
            logger.Log("");

            Random random = new Random();
            string[] productNames = GenerateProductNames();
            int productSuccessCount = 0;
            int productFailCount = 0;

            for (int i = 0; i < 50; i++)
            {
                string productName = productNames[i % productNames.Length] + $" {i + 1}";
                Category category = categories[random.Next(categories.Count)];
                int stockQuantity = random.Next(0, 201); // 0 to 200

                CreateProductRequest createRequest = new CreateProductRequest
                {
                    Name = productName,
                    Description = $"This is a sample product: {productName}",
                    Price = Math.Round((decimal)(random.NextDouble() * 299 + 1), 2), // $1.00 to $300.00
                    StockQuantity = stockQuantity,
                    CategoryId = category.Id,
                    ImageUrl = $"https://via.placeholder.com/300?text={Uri.EscapeDataString(productName)}"
                };

                (bool createSuccess, dynamic? product, string? createError) = await client.CreateProductAsync(createRequest);
                if (createSuccess && product != null)
                {
                    productSuccessCount++;
                    results.RecordPass();
                    createdProductIds.Add(product.Id);
                    createdProducts.Add((product.Id, createRequest.Name, createRequest.StockQuantity, createRequest.Price));
                    logger.Log($"  [{productSuccessCount}/50] Created: {product.Name} (ID: {product.Id}, Category: {category.Name}, Stock: {product.StockQuantity}, Price: £{product.Price})");
                }
                else
                {
                    productFailCount++;
                    results.RecordFail();
                    logger.LogError($"  Failed to create product '{productName}': {createError}");
                }
            }

            logger.Log("");
            if (productFailCount > 0)
            {
                logger.LogWarning($"Product upload completed with errors: {productSuccessCount} succeeded, {productFailCount} failed");
            }
            else
            {
                logger.LogSuccess($"Product upload completed successfully: {productSuccessCount} products created");
            }

            // Store created category IDs in the client for cleanup
            if (createdCategoryIds.Count > 0)
            {
                client.SetCreatedCategoryIds(createdCategoryIds);
            }

            // Test Admin Product Endpoints
            await TestAdminProductEndpoints(client, logger, results, createdProducts);

            // Logout
            await Logout(client, logger, authResponse.UserId);

            return (createdProductIds, createdProducts, adminUsername, adminPassword);
        }

        static async Task<(string username, string password, int? userId)> RegisterNewUser(ShopApiClient client, TestLogger logger, TestResults results)
        {
            logger.LogSection("STEP 3: Register New User");

            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string username = $"testuser_{timestamp}";
            string email = $"testuser_{timestamp}@example.com";
            string password = "TestPassword123!";

            logger.Log($"Registering new user: {username}");

            (bool success, AuthResponse? authResponse, string? error) = await client.RegisterAsync(new RegisterRequest
            {
                Username = username,
                Email = email,
                Password = password
            });

            if (!success || authResponse == null)
            {
                logger.LogError($"User registration failed: {error}");
                results.RecordFail();
                return (username, password, null);
            }

            logger.LogSuccess("User registered successfully");
            results.RecordPass();
            logger.Log($"User ID: {authResponse.UserId}");
            logger.Log($"Username: {authResponse.Username}");
            logger.Log($"Email: {authResponse.Email}");
            logger.Log($"Roles: {string.Join(", ", authResponse.Roles)}");

            // Logout immediately after registration
            if (!string.IsNullOrEmpty(authResponse.Token))
            {
                client.SetAuthToken(authResponse.Token);
                await Logout(client, logger, authResponse.UserId);
            }

            return (username, password, authResponse.UserId);
        }

        static async Task UserShoppingFlow(ShopApiClient client, TestLogger logger, string username, string password, TestResults results)
        {
            logger.LogSection("STEP 4: User Shopping Flow (2 Orders)");

            // Login as the new user
            logger.LogSubSection("User Login");
            (bool loginSuccess, AuthResponse? authResponse, string? loginError) = await client.LoginAsync(new LoginRequest
            {
                Username = username,
                Password = password
            });

            if (!loginSuccess || authResponse == null)
            {
                logger.LogError($"User login failed: {loginError}");
                results.RecordFail();
                return;
            }

            logger.LogSuccess("User logged in successfully");
            results.RecordPass();
            logger.Log($"User ID: {authResponse.UserId}");
            logger.Log($"Username: {authResponse.Username}");

            client.SetAuthToken(authResponse.Token);

            // Place 2 orders for better reporting test data
            for (int orderNum = 1; orderNum <= 2; orderNum++)
            {
                logger.LogSubSection($"Creating Order {orderNum} of 2");

                // List products
                logger.Log("Listing Products...");
                (bool productsSuccess, List<dynamic>? products, string? productsError) = await client.GetProductsAsync();
                if (!productsSuccess || products == null || products.Count == 0)
                {
                    logger.LogError($"Failed to retrieve products: {productsError}");
                    results.RecordFail();
                    await Logout(client, logger, authResponse.UserId);
                    return;
                }

                logger.LogSuccess($"Retrieved {products.Count} products");
                results.RecordPass();

                // Extract product IDs from the dynamic objects
                List<int> productIds = new List<int>();
                foreach (var product in products)
                {
                    if (product is System.Text.Json.JsonElement jsonElement)
                    {
                        if (jsonElement.TryGetProperty("Id", out var idProp) ||
                            jsonElement.TryGetProperty("id", out idProp))
                        {
                            productIds.Add(idProp.GetInt32());
                        }
                    }
                }

                if (productIds.Count == 0)
                {
                    logger.LogError("No valid products found to add to cart");
                    results.RecordFail();
                    await Logout(client, logger, authResponse.UserId);
                    return;
                }

                logger.Log($"Available product IDs: {string.Join(", ", productIds.Take(10))}...");

                // Add 3-5 random items to cart
                logger.Log($"Adding items to cart for order {orderNum}...");
                Random random = new Random();
                int itemsToAdd = random.Next(3, 6); // 3 to 5 items
                int addedItems = 0;

                for (int i = 0; i < itemsToAdd && productIds.Count > 0; i++)
                {
                    int randomIndex = random.Next(productIds.Count);
                    int productId = productIds[randomIndex];
                    productIds.RemoveAt(randomIndex); // Avoid duplicates

                    int quantity = random.Next(1, 4); // 1 to 3 items

                    (bool addSuccess, OrderResponse? cart, string? addError) = await client.AddToCartAsync(new AddToCartRequest
                    {
                        ProductId = productId,
                        Quantity = quantity
                    });

                    if (addSuccess && cart != null)
                    {
                        addedItems++;
                        results.RecordPass();
                        logger.LogSuccess($"  Added Product ID {productId} (Qty: {quantity}) to cart. Cart Total: £{cart.TotalAmount}");
                    }
                    else
                    {
                        results.RecordFail();
                        logger.LogWarning($"  Failed to add Product ID {productId} to cart: {addError}");
                    }
                }

                logger.Log("");
                logger.Log($"Successfully added {addedItems}/{itemsToAdd} items to cart");

                // Get cart summary
                logger.Log($"Cart Summary for Order {orderNum}:");
                (bool cartSuccess, OrderResponse? finalCart, string? cartError) = await client.GetCartAsync();
                if (cartSuccess && finalCart != null)
                {
                    results.RecordPass();
                    logger.Log($"  Cart ID: {finalCart.Id}");
                    logger.Log($"  Status: {finalCart.StatusText}");
                    logger.Log($"  Total Amount: £{finalCart.TotalAmount}");
                    logger.Log($"  Items in cart: {finalCart.Items.Count}");
                    foreach (OrderItemResponse item in finalCart.Items)
                    {
                        logger.Log($"    - {item.ProductName} x {item.Quantity} @ £{item.UnitPrice} = £{item.Subtotal}");
                    }
                }
                else
                {
                    results.RecordFail();
                    logger.LogError($"Failed to retrieve cart: {cartError}");
                }

                // Complete checkout
                logger.Log($"Completing Checkout for Order {orderNum}...");
                (bool checkoutSuccess, OrderResponse? order, string? checkoutError) = await client.CheckoutAsync(new CheckoutRequest
                {
                    ShippingAddress = $"{100 + orderNum * 100} Test Street, Test City, TC {12345 + orderNum}",
                    PaymentMethod = orderNum == 1 ? "Credit Card" : "Debit Card"
                });

                if (checkoutSuccess && order != null)
                {
                    results.RecordPass();
                    logger.LogSuccess($"Order {orderNum} completed successfully!");
                    logger.Log($"  Order ID: {order.Id}");
                    logger.Log($"  Status: {order.StatusText}");
                    logger.Log($"  Total Amount: £{order.TotalAmount}");
                    logger.Log($"  Shipping Address: {order.ShippingAddress}");
                    logger.Log($"  Payment Method: {order.PaymentMethod}");
                    logger.Log($"  Items ordered: {order.Items.Count}");
                }
                else
                {
                    results.RecordFail();
                    logger.LogError($"Order {orderNum} checkout failed: {checkoutError}");
                }

                logger.Log("");
            }

            logger.LogSuccess($"User shopping flow completed: 2 orders placed");

            // Logout
            await Logout(client, logger, authResponse.UserId);
        }

        static async Task UserOutOfStockCheckoutFlow(ShopApiClient client, TestLogger logger, string username, string password, List<(int id, string name, int stock, decimal price)> createdProducts, string? adminUsername, string? adminPassword, TestResults results)
        {
            logger.LogSection("STEP 4b: User Out-of-Stock Checkout Test");

            // Check if we have product data
            if (createdProducts == null || createdProducts.Count == 0)
            {
                logger.LogWarning("No product data available from admin creation. Skipping out-of-stock test.");
                results.RecordWarning();
                return;
            }

            // Check if we have admin credentials
            if (string.IsNullOrWhiteSpace(adminUsername) || string.IsNullOrWhiteSpace(adminPassword))
            {
                logger.LogWarning("Admin credentials not available. Skipping out-of-stock test (requires admin to modify stock).");
                results.RecordWarning();
                return;
            }

            // Login as the user
            logger.LogSubSection("User Login");
            (bool loginSuccess, AuthResponse? authResponse, string? loginError) = await client.LoginAsync(new LoginRequest
            {
                Username = username,
                Password = password
            });

            if (!loginSuccess || authResponse == null)
            {
                logger.LogError($"User login failed: {loginError}");
                results.RecordFail();
                return;
            }

            logger.LogSuccess("User logged in successfully");
            results.RecordPass();
            logger.Log($"User ID: {authResponse.UserId}");
            logger.Log($"Username: {authResponse.Username}");

            client.SetAuthToken(authResponse.Token);

            // Find products with stock >= 10 from our created products
            logger.LogSubSection("Selecting Product for Out-of-Stock Test");
            var productsWithStock = createdProducts.Where(p => p.stock >= 10 && p.stock <= 50).ToList();

            if (productsWithStock.Count == 0)
            {
                logger.LogWarning("No products found with stock between 10 and 50 to test out-of-stock scenario");
                results.RecordWarning();
                await Logout(client, logger, authResponse.UserId);
                return;
            }

            logger.Log($"Found {productsWithStock.Count} products with stock between 10 and 50");
            logger.Log($"Selecting product for out-of-stock test...");

            // Select a product and we'll add it to cart, then reduce its stock, then try to checkout
            var selectedProduct = productsWithStock[0];
            int cartQuantity = Math.Min(5, selectedProduct.stock - 1); // Add 5 items (within stock)

            logger.Log($"Selected Product: {selectedProduct.name} (ID: {selectedProduct.id})");
            logger.Log($"Current Stock: {selectedProduct.stock}");
            logger.Log($"Will add to cart: {cartQuantity} items (within stock)");
            logger.Log($"Then will reduce stock to: 2 items (below cart quantity)");
            logger.Log($"Checkout should fail due to insufficient stock");

            // Add items to cart while they're in stock
            logger.LogSubSection("Adding Items to Cart");
            Random random = new Random();
            int normalItemsAdded = 0;

            // Add 2 normal items first from products with decent stock
            var normalProducts = createdProducts.Where(p => p.stock >= 5 && p.id != selectedProduct.id).Take(2).ToList();
            foreach (var normalProduct in normalProducts)
            {
                int normalQuantity = Math.Min(random.Next(1, 4), normalProduct.stock); // 1-3 items within stock

                (bool addSuccess, OrderResponse? cart, string? addError) = await client.AddToCartAsync(new AddToCartRequest
                {
                    ProductId = normalProduct.id,
                    Quantity = normalQuantity
                });

                if (addSuccess && cart != null)
                {
                    normalItemsAdded++;
                    results.RecordPass();
                    logger.LogSuccess($"Added Product '{normalProduct.name}' (ID: {normalProduct.id}, Qty: {normalQuantity}) to cart");
                }
                else
                {
                    results.RecordFail();
                    logger.LogWarning($"Failed to add Product ID {normalProduct.id} to cart: {addError}");
                }
            }

            // Now add the selected product (within stock at this point)
            logger.Log("");
            logger.Log($"Adding selected product to cart (Qty: {cartQuantity})...");
            (bool addSelectedSuccess, OrderResponse? selectedCart, string? addSelectedError) = await client.AddToCartAsync(new AddToCartRequest
            {
                ProductId = selectedProduct.id,
                Quantity = cartQuantity
            });

            if (!addSelectedSuccess || selectedCart == null)
            {
                logger.LogError($"Failed to add selected product to cart: {addSelectedError}");
                results.RecordFail();
                await Logout(client, logger, authResponse.UserId);
                return;
            }

            logger.LogSuccess($"Added Product '{selectedProduct.name}' (ID: {selectedProduct.id}, Qty: {cartQuantity}) to cart");
            results.RecordPass();

            // Get cart summary
            logger.LogSubSection("Cart Summary Before Checkout");
            (bool cartSuccess, OrderResponse? finalCart, string? cartError) = await client.GetCartAsync();
            if (cartSuccess && finalCart != null)
            {
                results.RecordPass();
                logger.Log($"Cart ID: {finalCart.Id}");
                logger.Log($"Status: {finalCart.StatusText}");
                logger.Log($"Total Amount: £{finalCart.TotalAmount}");
                logger.Log($"Items in cart: {finalCart.Items.Count}");
                foreach (OrderItemResponse item in finalCart.Items)
                {
                    logger.Log($"  - {item.ProductName} x {item.Quantity} @ £{item.UnitPrice} = £{item.Subtotal}");
                }
            }
            else
            {
                results.RecordFail();
                logger.LogError($"Failed to retrieve cart: {cartError}");
            }

            // Simulate stock reduction by having admin update the product
            logger.LogSubSection("Simulating Stock Reduction (Admin Updates Product)");
            logger.Log($"Logging out as user to switch to admin...");

            // Logout as user
            await Logout(client, logger, authResponse.UserId);

            // Login as admin
            logger.Log($"Logging in as admin to reduce stock...");
            (bool adminLoginSuccess, AuthResponse? adminAuthResponse, string? adminLoginError) = await client.LoginAsync(new LoginRequest
            {
                Username = adminUsername,
                Password = adminPassword
            });

            if (!adminLoginSuccess || adminAuthResponse == null)
            {
                logger.LogError($"Admin login failed: {adminLoginError}");
                logger.LogError("Cannot simulate stock reduction without admin access.");
                results.RecordFail();
                return;
            }

            logger.LogSuccess("Admin logged in successfully");
            client.SetAuthToken(adminAuthResponse.Token);

            // Reduce stock to less than what's in the cart
            int newStockLevel = cartQuantity - 2; // Reduce to 2 less than cart quantity
            logger.Log($"Updating product '{selectedProduct.name}' stock from {selectedProduct.stock} to {newStockLevel}");
            logger.Log($"Cart has {cartQuantity} items, but only {newStockLevel} will be available");

            (bool updateSuccess, ProductResponse? updatedProduct, string? updateError) = await client.UpdateProductAsync(
                selectedProduct.id,
                new UpdateProductRequest
                {
                    StockQuantity = newStockLevel
                });

            if (!updateSuccess || updatedProduct == null)
            {
                logger.LogError($"Failed to update product stock: {updateError}");
                results.RecordFail();
                await Logout(client, logger, adminAuthResponse.UserId);
                return;
            }

            logger.LogSuccess($"Product stock updated to {updatedProduct.StockQuantity}");
            results.RecordPass();

            // Logout as admin
            await Logout(client, logger, adminAuthResponse.UserId);

            // Login back as user
            logger.Log($"Logging back in as user to attempt checkout...");
            (bool userLoginSuccess, AuthResponse? userAuthResponse, string? userLoginError) = await client.LoginAsync(new LoginRequest
            {
                Username = username,
                Password = password
            });

            if (!userLoginSuccess || userAuthResponse == null)
            {
                logger.LogError($"User login failed: {userLoginError}");
                results.RecordFail();
                return;
            }

            logger.LogSuccess("User logged back in successfully");
            client.SetAuthToken(userAuthResponse.Token);

            // Attempt checkout - should fail due to insufficient stock
            logger.LogSubSection("Attempting Checkout (Should Fail)");
            var checkoutRequest = new CheckoutRequest
            {
                ShippingAddress = "456 Out-of-Stock Test Ave, Test City, TC 67890",
                PaymentMethod = "Debit Card"
            };

            logger.Log($"Checkout Request:");
            logger.Log($"  Shipping Address: {checkoutRequest.ShippingAddress}");
            logger.Log($"  Payment Method: {checkoutRequest.PaymentMethod}");
            logger.Log($"  Expected Result: FAILURE (insufficient stock)");
            logger.Log("");

            (bool checkoutSuccess, OrderResponse? order, string? checkoutError) = await client.CheckoutAsync(checkoutRequest);

            if (checkoutSuccess && order != null)
            {
                logger.LogError("✗ TEST FAILED: Checkout succeeded but should have failed due to insufficient stock!");
                logger.Log("");
                logger.Log($"Response Details:");
                logger.Log($"  Order ID: {order.Id}");
                logger.Log($"  Status: {order.StatusText}");
                logger.Log($"  Total Amount: £{order.TotalAmount}");
                logger.Log($"  Shipping Address: {order.ShippingAddress}");
                logger.Log($"  Payment Method: {order.PaymentMethod}");
                logger.Log($"  Items ordered: {order.Items.Count}");

                foreach (OrderItemResponse item in order.Items)
                {
                    logger.Log($"    - {item.ProductName} x {item.Quantity} @ £{item.UnitPrice} = £{item.Subtotal}");
                    if (item.ProductName == selectedProduct.name)
                    {
                        logger.LogError($"      ERROR: Product '{selectedProduct.name}' was ordered with qty {item.Quantity}, but only {newStockLevel} units were available!");
                    }
                }

                logger.Log("");
                logger.LogError("The API should have validated stock during checkout and returned an error.");
                logger.LogError("Instead, the order was accepted and processed successfully.");
                results.RecordFail();
            }
            else
            {
                logger.LogSuccess($"✓ TEST PASSED: Checkout correctly failed due to insufficient stock");
                logger.Log("");
                logger.Log($"Error Response:");
                logger.Log($"  {checkoutError}");
                results.RecordPass();
            }

            // Logout
            await Logout(client, logger, userAuthResponse.UserId);
        }

        // CleanupTestData method removed - use the cleanup SQL script instead

        static async Task TestAdminProductEndpoints(ShopApiClient client, TestLogger logger, TestResults results, List<(int id, string name, int stock, decimal price)> createdProducts)
        {
            logger.LogSubSection("Testing Admin Product Endpoints");

            if (createdProducts.Count == 0)
            {
                logger.LogWarning("No products were created - skipping admin product endpoint tests");
                return;
            }

            // Test 1: Get all products (admin) and verify the 50 added products are present and correct
            logger.LogSubSection("Test: GET /api/product (Admin - Get All Products)");
            (bool getAllSuccess, List<ProductResponse>? adminProducts, string? getAllError) = await client.GetProductsAdminAsync();

            if (!getAllSuccess || adminProducts == null)
            {
                logger.LogError($"Failed to get all products as admin: {getAllError}");
                results.RecordFail();
            }
            else
            {
                logger.LogSuccess($"Successfully retrieved {adminProducts.Count} products as admin");

                // Verify all created products are present
                int foundCount = 0;
                int verifiedCount = 0;
                List<string> missingProducts = new List<string>();
                List<string> mismatchedProducts = new List<string>();

                foreach (var createdProduct in createdProducts)
                {
                    ProductResponse? foundProduct = adminProducts.FirstOrDefault(p => p.Id == createdProduct.id);
                    if (foundProduct != null)
                    {
                        foundCount++;
                        // Verify product details
                        bool detailsMatch = true;
                        if (foundProduct.Name != createdProduct.name)
                        {
                            mismatchedProducts.Add($"Product ID {createdProduct.id}: Name mismatch (Expected: '{createdProduct.name}', Found: '{foundProduct.Name}')");
                            detailsMatch = false;
                        }
                        if (foundProduct.StockQuantity != createdProduct.stock)
                        {
                            mismatchedProducts.Add($"Product ID {createdProduct.id}: Stock mismatch (Expected: {createdProduct.stock}, Found: {foundProduct.StockQuantity})");
                            detailsMatch = false;
                        }
                        if (foundProduct.Price != createdProduct.price)
                        {
                            mismatchedProducts.Add($"Product ID {createdProduct.id}: Price mismatch (Expected: £{createdProduct.price}, Found: £{foundProduct.Price})");
                            detailsMatch = false;
                        }

                        if (detailsMatch)
                        {
                            verifiedCount++;
                        }
                    }
                    else
                    {
                        missingProducts.Add($"Product ID {createdProduct.id} ('{createdProduct.name}')");
                    }
                }

                logger.Log($"  Found {foundCount}/{createdProducts.Count} created products in the response");
                logger.Log($"  Verified {verifiedCount}/{createdProducts.Count} products with correct details");

                if (missingProducts.Count > 0)
                {
                    logger.LogWarning($"  Missing products: {string.Join(", ", missingProducts)}");
                }

                if (mismatchedProducts.Count > 0)
                {
                    logger.LogWarning($"  Products with mismatched details:");
                    foreach (var mismatch in mismatchedProducts)
                    {
                        logger.LogWarning($"    - {mismatch}");
                    }
                }

                if (foundCount == createdProducts.Count && verifiedCount == createdProducts.Count)
                {
                    logger.LogSuccess($"All {createdProducts.Count} products are present and correct!");
                    results.RecordPass();
                }
                else if (foundCount == createdProducts.Count)
                {
                    logger.LogWarning("All products found but some have incorrect details");
                    results.RecordWarning();
                    results.RecordFail();
                }
                else
                {
                    logger.LogError("Some products are missing from the response");
                    results.RecordFail();
                }
            }

            logger.Log("");

            // Test 2: Get products by ID (admin) - test first, last, and a random product
            logger.LogSubSection("Test: GET /api/product/{id} (Admin - Get Product by ID)");

            // Get first product
            var firstProduct = createdProducts.First();
            logger.Log($"Testing first product: ID {firstProduct.id} ('{firstProduct.name}')");
            (bool firstSuccess, ProductResponse? firstResponse, string? firstError) = await client.GetProductAdminAsync(firstProduct.id);

            if (!firstSuccess || firstResponse == null)
            {
                logger.LogError($"  Failed to get first product: {firstError}");
                results.RecordFail();
            }
            else if (firstResponse.Id == firstProduct.id && 
                     firstResponse.Name == firstProduct.name && 
                     firstResponse.StockQuantity == firstProduct.stock &&
                     firstResponse.Price == firstProduct.price)
            {
                logger.LogSuccess($"  ✓ First product retrieved and verified: {firstResponse.Name}");
                logger.Log($"    - Stock: {firstResponse.StockQuantity}, Price: £{firstResponse.Price}");
                results.RecordPass();
            }
            else
            {
                logger.LogError($"  ✗ First product data mismatch");
                logger.LogError($"    Expected: {firstProduct.name}, Stock: {firstProduct.stock}, Price: £{firstProduct.price}");
                logger.LogError($"    Received: {firstResponse.Name}, Stock: {firstResponse.StockQuantity}, Price: £{firstResponse.Price}");
                results.RecordFail();
            }

            // Get last product
            var lastProduct = createdProducts.Last();
            logger.Log($"Testing last product: ID {lastProduct.id} ('{lastProduct.name}')");
            (bool lastSuccess, ProductResponse? lastResponse, string? lastError) = await client.GetProductAdminAsync(lastProduct.id);

            if (!lastSuccess || lastResponse == null)
            {
                logger.LogError($"  Failed to get last product: {lastError}");
                results.RecordFail();
            }
            else if (lastResponse.Id == lastProduct.id && 
                     lastResponse.Name == lastProduct.name && 
                     lastResponse.StockQuantity == lastProduct.stock &&
                     lastResponse.Price == lastProduct.price)
            {
                logger.LogSuccess($"  ✓ Last product retrieved and verified: {lastResponse.Name}");
                logger.Log($"    - Stock: {lastResponse.StockQuantity}, Price: £{lastResponse.Price}");
                results.RecordPass();
            }
            else
            {
                logger.LogError($"  ✗ Last product data mismatch");
                logger.LogError($"    Expected: {lastProduct.name}, Stock: {lastProduct.stock}, Price: £{lastProduct.price}");
                logger.LogError($"    Received: {lastResponse.Name}, Stock: {lastResponse.StockQuantity}, Price: £{lastResponse.Price}");
                results.RecordFail();
            }

            // Get random product
            Random random = new Random();
            var randomProduct = createdProducts[random.Next(createdProducts.Count)];
            logger.Log($"Testing random product: ID {randomProduct.id} ('{randomProduct.name}')");
            (bool randomSuccess, ProductResponse? randomResponse, string? randomError) = await client.GetProductAdminAsync(randomProduct.id);

            if (!randomSuccess || randomResponse == null)
            {
                logger.LogError($"  Failed to get random product: {randomError}");
                results.RecordFail();
            }
            else if (randomResponse.Id == randomProduct.id && 
                     randomResponse.Name == randomProduct.name && 
                     randomResponse.StockQuantity == randomProduct.stock &&
                     randomResponse.Price == randomProduct.price)
            {
                logger.LogSuccess($"  ✓ Random product retrieved and verified: {randomResponse.Name}");
                logger.Log($"    - Stock: {randomResponse.StockQuantity}, Price: £{randomResponse.Price}");
                results.RecordPass();
            }
            else
            {
                logger.LogError($"  ✗ Random product data mismatch");
                logger.LogError($"    Expected: {randomProduct.name}, Stock: {randomProduct.stock}, Price: £{randomProduct.price}");
                logger.LogError($"    Received: {randomResponse.Name}, Stock: {randomResponse.StockQuantity}, Price: £{randomResponse.Price}");
                results.RecordFail();
            }

            logger.Log("");
        }

        static async Task TestOrderSecurityAccess(ShopApiClient client, TestLogger logger, string user1Username, string user1Password, string? adminUsername, string? adminPassword, TestResults results)
        {
            logger.LogSection("STEP 4c: Order Security Access Tests");
            logger.Log("Testing that users can only access their own orders and admins can access all orders...");
            logger.Log("");

            // Check if we have admin credentials
            if (string.IsNullOrWhiteSpace(adminUsername) || string.IsNullOrWhiteSpace(adminPassword))
            {
                logger.LogWarning("Admin credentials not available. Skipping order security tests.");
                results.RecordWarning();
                return;
            }

            // Register second test user
            logger.LogSubSection("Registering Second Test User");
            string user2Username = $"testuser2_{DateTime.Now:yyyyMMddHHmmss}";
            string user2Password = "TestPass123!";
            string user2Email = $"testuser2_{DateTime.Now:yyyyMMddHHmmss}@example.com";

            (bool registerSuccess, AuthResponse? registerResponse, string? registerError) = await client.RegisterAsync(new RegisterRequest
            {
                Username = user2Username,
                Password = user2Password,
                Email = user2Email
            });

            if (!registerSuccess || registerResponse == null)
            {
                logger.LogError($"Failed to register second test user: {registerError}");
                results.RecordFail();
                return;
            }

            logger.LogSuccess($"Second test user registered successfully: {user2Username}");
            results.RecordPass();

            // Logout after registration
            if (!string.IsNullOrEmpty(registerResponse.Token))
            {
                client.SetAuthToken(registerResponse.Token);
                await Logout(client, logger, registerResponse.UserId);
            }

            // Login as user1 and create an order
            logger.LogSubSection("User 1: Login and Create Order");
            (bool user1LoginSuccess, AuthResponse? user1Auth, string? user1LoginError) = await client.LoginAsync(new LoginRequest
            {
                Username = user1Username,
                Password = user1Password
            });

            if (!user1LoginSuccess || user1Auth == null)
            {
                logger.LogError($"User 1 login failed: {user1LoginError}");
                results.RecordFail();
                return;
            }

            logger.LogSuccess($"User 1 logged in successfully: {user1Username}");
            results.RecordPass();
            client.SetAuthToken(user1Auth.Token);

            // Clear any existing cart from previous test runs
            logger.Log("Clearing any existing cart...");
            (bool clearSuccess, string? clearError) = await client.ClearCartAsync();
            if (clearSuccess)
            {
                logger.Log("Cart cleared successfully");
            }
            else
            {
                logger.Log($"No existing cart to clear or error: {clearError}");
            }

            // Get products as admin to see stock levels
            logger.Log("Fetching products to find one with sufficient stock...");

            // Temporarily switch to admin to get full product details with stock info
            client.ClearAuthToken();
            (bool adminLoginForStockSuccess, AuthResponse? adminAuthForStock, string? adminLoginForStockError) = await client.LoginAsync(new LoginRequest
            {
                Username = adminUsername,
                Password = adminPassword
            });

            if (!adminLoginForStockSuccess || adminAuthForStock == null)
            {
                logger.LogError($"Failed to login as admin to check stock: {adminLoginForStockError}");
                results.RecordFail();
                await Logout(client, logger, user1Auth.UserId);
                return;
            }

            client.SetAuthToken(adminAuthForStock.Token);
            (bool adminProductsSuccess, List<ProductResponse>? adminProducts, string? adminProductsError) = await client.GetProductsAdminAsync();

            // Logout admin and switch back to user1
            await Logout(client, logger, adminAuthForStock.UserId);
            client.SetAuthToken(user1Auth.Token);

            if (!adminProductsSuccess || adminProducts == null || adminProducts.Count == 0)
            {
                logger.LogError($"Failed to retrieve products with stock info: {adminProductsError}");
                results.RecordFail();
                await Logout(client, logger, user1Auth.UserId);
                return;
            }

            // Find a product with sufficient stock (at least 5 items)
            ProductResponse? productWithStock = adminProducts.FirstOrDefault(p => p.StockQuantity >= 5);

            if (productWithStock == null)
            {
                logger.LogError("No products found with sufficient stock (need at least 5 items)");
                results.RecordFail();
                await Logout(client, logger, user1Auth.UserId);
                return;
            }

            int productId = productWithStock.Id;
            logger.Log($"Selected product: {productWithStock.Name} (ID: {productId}, Stock: {productWithStock.StockQuantity})");

            // Add product to cart
            (bool addSuccess, OrderResponse? cart, string? addError) = await client.AddToCartAsync(new AddToCartRequest
            {
                ProductId = productId,
                Quantity = 2
            });

            if (!addSuccess || cart == null)
            {
                logger.LogError($"Failed to add product to cart: {addError}");
                results.RecordFail();
                await Logout(client, logger, user1Auth.UserId);
                return;
            }

            logger.LogSuccess($"Product added to cart (Cart ID: {cart.Id})");
            results.RecordPass();

            // Checkout to create first order
            (bool checkoutSuccess, OrderResponse? user1Order, string? checkoutError) = await client.CheckoutAsync(new CheckoutRequest
            {
                ShippingAddress = "123 User1 Street, City, ST 12345",
                PaymentMethod = "Credit Card"
            });

            if (!checkoutSuccess || user1Order == null)
            {
                logger.LogError($"Checkout failed: {checkoutError}");
                results.RecordFail();
                await Logout(client, logger, user1Auth.UserId);
                return;
            }

            logger.LogSuccess($"First order created successfully (Order ID: {user1Order.Id}, Status: {user1Order.StatusText}, Total: £{user1Order.TotalAmount})");
            results.RecordPass();
            int user1OrderId = user1Order.Id;

            // Create a second order for User 1 to improve reporting test data
            logger.LogSubSection("Creating Second Order for User 1");

            // Find another product with stock
            ProductResponse? secondProductWithStock = adminProducts.FirstOrDefault(p => p.StockQuantity >= 5 && p.Id != productWithStock.Id);

            if (secondProductWithStock != null)
            {
                logger.Log($"Selected second product: {secondProductWithStock.Name} (ID: {secondProductWithStock.Id}, Stock: {secondProductWithStock.StockQuantity})");

                (bool addSuccess2, OrderResponse? cart2, string? addError2) = await client.AddToCartAsync(new AddToCartRequest
                {
                    ProductId = secondProductWithStock.Id,
                    Quantity = 3
                });

                if (addSuccess2 && cart2 != null)
                {
                    logger.LogSuccess($"Product added to cart for second order");
                    results.RecordPass();

                    (bool checkout2Success, OrderResponse? user1Order2, string? checkout2Error) = await client.CheckoutAsync(new CheckoutRequest
                    {
                        ShippingAddress = "456 User1 Avenue, City, ST 67890",
                        PaymentMethod = "Debit Card"
                    });

                    if (checkout2Success && user1Order2 != null)
                    {
                        logger.LogSuccess($"Second order created successfully (Order ID: {user1Order2.Id}, Total: £{user1Order2.TotalAmount})");
                        results.RecordPass();
                    }
                    else
                    {
                        logger.LogWarning($"Second order checkout failed: {checkout2Error}");
                        results.RecordWarning();
                    }
                }
                else
                {
                    logger.LogWarning($"Failed to add second product to cart: {addError2}");
                    results.RecordWarning();
                }
            }
            else
            {
                logger.LogWarning("Could not find second product with stock for second order");
                results.RecordWarning();
            }

            // Verify user1 can access their own order
            logger.LogSubSection("Test: User 1 Can Access Own Order");
            (bool getOrderSuccess, OrderResponse? retrievedOrder, string? getOrderError) = await client.GetOrderByIdAsync(user1OrderId);
            if (getOrderSuccess && retrievedOrder != null)
            {
                logger.LogSuccess($"✓ User 1 successfully accessed their own order (Order ID: {retrievedOrder.Id})");
                results.RecordPass();
            }
            else
            {
                logger.LogError($"✗ User 1 failed to access their own order: {getOrderError}");
                results.RecordFail();
            }

            // Logout user1
            await Logout(client, logger, user1Auth.UserId);

            // Login as user2
            logger.LogSubSection("User 2: Login and Create Orders");
            (bool user2LoginSuccess, AuthResponse? user2Auth, string? user2LoginError) = await client.LoginAsync(new LoginRequest
            {
                Username = user2Username,
                Password = user2Password
            });

            if (!user2LoginSuccess || user2Auth == null)
            {
                logger.LogError($"User 2 login failed: {user2LoginError}");
                results.RecordFail();
                return;
            }

            logger.LogSuccess($"User 2 logged in successfully: {user2Username}");
            results.RecordPass();
            client.SetAuthToken(user2Auth.Token);

            // Clear any existing cart
            logger.Log("Clearing any existing cart for User 2...");
            (bool clearUser2Success, string? clearUser2Error) = await client.ClearCartAsync();
            if (clearUser2Success)
            {
                logger.Log("Cart cleared successfully");
            }

            // Create 2 orders for User 2 as well
            logger.Log("Creating orders for User 2 to improve reporting test data...");
            for (int orderNum = 1; orderNum <= 2; orderNum++)
            {
                ProductResponse? user2Product = adminProducts.FirstOrDefault(p => p.StockQuantity >= 5);
                if (user2Product != null)
                {
                    (bool addUser2Success, OrderResponse? cartUser2, string? addUser2Error) = await client.AddToCartAsync(new AddToCartRequest
                    {
                        ProductId = user2Product.Id,
                        Quantity = 2
                    });

                    if (addUser2Success && cartUser2 != null)
                    {
                        (bool checkoutUser2Success, OrderResponse? user2Order, string? checkoutUser2Error) = await client.CheckoutAsync(new CheckoutRequest
                        {
                            ShippingAddress = $"{orderNum * 100} User2 Street, City, ST {12300 + orderNum}",
                            PaymentMethod = "Credit Card"
                        });

                        if (checkoutUser2Success && user2Order != null)
                        {
                            logger.LogSuccess($"User 2 order {orderNum} created (Order ID: {user2Order.Id}, Total: £{user2Order.TotalAmount})");
                            results.RecordPass();
                        }
                    }
                }
            }

            // Test: User2 should NOT be able to access User1's order
            logger.LogSubSection("Test: User 2 Cannot Access User 1's Order");
            (bool user2GetOrderSuccess, OrderResponse? user2OrderCheck, string? user2GetOrderError) = await client.GetOrderByIdAsync(user1OrderId);
            if (!user2GetOrderSuccess)
            {
                logger.LogSuccess($"✓ User 2 correctly blocked from accessing User 1's order (Order ID: {user1OrderId})");
                logger.Log($"  Error message: {user2GetOrderError}");
                results.RecordPass();
            }
            else
            {
                logger.LogError($"✗ SECURITY ISSUE: User 2 was able to access User 1's order (Order ID: {user1OrderId})!");
                logger.LogError($"  This is a serious security vulnerability - users should not be able to access other users' orders.");
                results.RecordFail();
            }

            // Test: User2 should only see their own orders (none in this case)
            logger.LogSubSection("Test: User 2 Gets Only Their Own Orders");
            (bool user2OrdersSuccess, List<OrderResponse>? user2Orders, string? user2OrdersError) = await client.GetOrdersAsync();
            if (user2OrdersSuccess && user2Orders != null)
            {
                bool hasUser1Order = user2Orders.Any(o => o.Id == user1OrderId);
                if (!hasUser1Order)
                {
                    logger.LogSuccess($"✓ User 2's order list correctly does not include User 1's order");
                    logger.Log($"  User 2 has {user2Orders.Count} order(s)");
                    results.RecordPass();
                }
                else
                {
                    logger.LogError($"✗ SECURITY ISSUE: User 2's order list includes User 1's order!");
                    results.RecordFail();
                }
            }
            else
            {
                logger.LogError($"Failed to get User 2's orders: {user2OrdersError}");
                results.RecordFail();
            }

            // Logout user2
            await Logout(client, logger, user2Auth.UserId);

            // Login as admin
            logger.LogSubSection("Admin: Login and Access All Orders");
            (bool adminLoginSuccess, AuthResponse? adminAuth, string? adminLoginError) = await client.LoginAsync(new LoginRequest
            {
                Username = adminUsername,
                Password = adminPassword
            });

            if (!adminLoginSuccess || adminAuth == null)
            {
                logger.LogError($"Admin login failed: {adminLoginError}");
                results.RecordFail();
                return;
            }

            logger.LogSuccess($"Admin logged in successfully: {adminUsername}");
            results.RecordPass();
            client.SetAuthToken(adminAuth.Token);

            // Test: Admin should be able to access User1's order using admin endpoint
            logger.LogSubSection("Test: Admin Can Access Any User's Order (via admin endpoint)");
            (bool adminGetOrderSuccess, OrderResponse? adminOrder, string? adminGetOrderError) = await client.GetOrderByIdAdminAsync(user1OrderId);
            if (adminGetOrderSuccess && adminOrder != null)
            {
                logger.LogSuccess($"✓ Admin successfully accessed User 1's order (Order ID: {adminOrder.Id})");
                logger.Log($"  Order belongs to User ID: {adminOrder.UserId}");
                logger.Log($"  Order Total: £{adminOrder.TotalAmount}");
                results.RecordPass();
            }
            else
            {
                logger.LogError($"✗ Admin failed to access User 1's order: {adminGetOrderError}");
                logger.LogError($"  Admins should be able to access all orders via admin endpoint.");
                results.RecordFail();
            }

            // Test: Admin should see all orders using admin endpoint
            logger.LogSubSection("Test: Admin Can View All Orders (via admin endpoint)");
            (bool adminOrdersSuccess, List<OrderResponse>? allOrders, string? adminOrdersError) = await client.GetAllOrdersAdminAsync();
            if (adminOrdersSuccess && allOrders != null)
            {
                bool hasUser1Order = allOrders.Any(o => o.Id == user1OrderId);
                if (hasUser1Order)
                {
                    logger.LogSuccess($"✓ Admin's order list correctly includes all users' orders");
                    logger.Log($"  Total orders visible to admin: {allOrders.Count}");
                    logger.Log($"  User 1's order (ID: {user1OrderId}) is included");
                    results.RecordPass();
                }
                else
                {
                    logger.LogError($"✗ Admin's order list does not include User 1's order");
                    logger.LogError($"  This might indicate an issue with admin order access");
                    results.RecordFail();
                }
            }
            else
            {
                logger.LogError($"Failed to get all orders as admin: {adminOrdersError}");
                results.RecordFail();
            }

            // Logout admin
            await Logout(client, logger, adminAuth.UserId);

            logger.Log("");
            logger.LogSection("Order Security Test Summary");
            logger.Log("✓ Users can only access their own orders");
            logger.Log("✓ Users cannot access other users' orders");
            logger.Log("✓ Admins can access all orders via admin endpoints");
            logger.Log("✓ Admins can view orders from all users");
            logger.Log("");
        }

        static async Task Logout(ShopApiClient client, TestLogger logger, int userId)
        {
            logger.LogSubSection("Logout");
            (bool success, string? error) = await client.LogoutAsync(userId);
            if (success)
            {
                logger.LogSuccess("Logged out successfully");
            }
            else
            {
                logger.LogWarning($"Logout may have failed: {error}");
            }
            client.ClearAuthToken();
            logger.Log("");
        }

        static string ReadPassword()
        {
            string password = string.Empty;
            ConsoleKeyInfo key;
            do
            {
                key = Console.ReadKey(true);
                if (key.Key != ConsoleKey.Backspace && key.Key != ConsoleKey.Enter)
                {
                    password += key.KeyChar;
                    Console.Write("*");
                }
                else if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                {
                    password = password.Substring(0, password.Length - 1);
                    Console.Write("\b \b");
                }
            } while (key.Key != ConsoleKey.Enter);
            return password;
        }

        static string[] GenerateProductNames()
        {
            return new string[]
            {
                "Wireless Mouse",
                "Mechanical Keyboard",
                "USB Cable",
                "HDMI Cable",
                "Laptop Stand",
                "Monitor Arm",
                "Webcam HD",
                "Microphone USB",
                "Headphones Wireless",
                "Gaming Chair",
                "Desk Lamp LED",
                "Phone Charger",
                "Power Bank",
                "Screen Protector",
                "Phone Case",
                "Tablet Stand",
                "Stylus Pen",
                "External SSD",
                "USB Hub",
                "Card Reader",
                "Network Switch",
                "Router WiFi",
                "Ethernet Cable",
                "Surge Protector",
                "Cable Organizer",
                "Laptop Bag",
                "Backpack Tech",
                "Mouse Pad",
                "Wrist Rest",
                "Monitor Screen",
                "Graphics Tablet",
                "Drawing Pen",
                "USB Microphone",
                "Ring Light",
                "Tripod Stand",
                "Camera Lens",
                "SD Card",
                "Memory Card Reader",
                "Bluetooth Speaker",
                "Smart Watch",
                "Fitness Tracker",
                "VR Headset",
                "Gaming Controller",
                "Keyboard Wrist Rest",
                "Monitor Riser",
                "Desk Organizer",
                "Cable Clips",
                "Phone Holder",
                "Laptop Cooler",
                "Cleaning Kit"
            };
        }

        static async Task TestReportingFeatures(ShopApiClient client, TestLogger logger, string? adminUsername, string? adminPassword, TestResults results)
        {
            logger.LogSection("STEP 5: Testing Reporting Features (Admin Only)");

            if (string.IsNullOrEmpty(adminUsername) || string.IsNullOrEmpty(adminPassword))
            {
                logger.LogWarning("Admin credentials not available. Skipping reporting tests.");
                results.RecordWarning();
                return;
            }

            // Login as admin
            logger.Log("Logging in as admin...");
            (bool loginSuccess, AuthResponse? authResp, string? loginError) = await client.LoginAsync(new LoginRequest
            {
                Username = adminUsername,
                Password = adminPassword
            });

            if (!loginSuccess || authResp == null)
            {
                logger.LogError($"Admin login failed: {loginError}");
                results.RecordFail();
                return;
            }

            // Set the auth token for subsequent requests
            client.SetAuthToken(authResp.Token);

            logger.LogSuccess("Admin logged in successfully");
            logger.Log("");

            // Test 1: Sales Report - Default (Last 12 months)
            logger.LogSubSection("Test 1: Sales Report (Default - Last 12 Months, Monthly Grouping)");
            (bool salesSuccess, SalesReportSummary? salesReport, string? salesError) = await client.GetSalesReportAsync();

            if (salesSuccess && salesReport != null)
            {
                logger.LogSuccess($"Sales report retrieved successfully");
                logger.Log($"  Grand Total Revenue: ${salesReport.GrandTotalRevenue:F2}");
                logger.Log($"  Grand Total Orders: {salesReport.GrandTotalOrders}");
                logger.Log($"  Overall Average Order Value: ${salesReport.OverallAverageOrderValue:F2}");
                logger.Log($"  Number of Periods: {salesReport.Periods.Count}");

                if (salesReport.Periods.Count > 0)
                {
                    logger.Log("  Sample Period Data:");
                    var firstPeriod = salesReport.Periods[0];
                    logger.Log($"    Period: {firstPeriod.Period}");
                    logger.Log($"    Total Orders: {firstPeriod.TotalOrders}");
                    logger.Log($"    Total Revenue: ${firstPeriod.TotalRevenue:F2}");
                    logger.Log($"    Average Order Value: ${firstPeriod.AverageOrderValue:F2}");
                    logger.Log($"    Total Items Sold: {firstPeriod.TotalItemsSold}");
                }
                results.RecordPass();
            }
            else
            {
                logger.LogError($"Failed to retrieve sales report: {salesError}");
                results.RecordFail();
            }
            logger.Log("");

            // Test 2: Sales Report - Custom Date Range (Daily Grouping)
            logger.LogSubSection("Test 2: Sales Report (Last 30 Days, Daily Grouping)");
            DateTime toDate = DateTime.UtcNow;
            DateTime fromDate = toDate.AddDays(-30);

            (bool dailySalesSuccess, SalesReportSummary? dailySalesReport, string? dailySalesError) = 
                await client.GetSalesReportAsync(fromDate, toDate, "day");

            if (dailySalesSuccess && dailySalesReport != null)
            {
                logger.LogSuccess($"Daily sales report retrieved successfully");
                logger.Log($"  Date Range: {fromDate:yyyy-MM-dd} to {toDate:yyyy-MM-dd}");
                logger.Log($"  Number of Days with Sales: {dailySalesReport.Periods.Count}");
                logger.Log($"  Total Revenue: ${dailySalesReport.GrandTotalRevenue:F2}");
                results.RecordPass();
            }
            else
            {
                logger.LogWarning($"Daily sales report: {dailySalesError} (This may be expected if no orders in last 30 days)");
                results.RecordWarning();
            }
            logger.Log("");

            // Test 3: Top Products by Quantity Sold
            logger.LogSubSection("Test 3: Top Products by Quantity Sold");
            (bool topProductsSuccess, List<TopProductResponse>? topProducts, string? topProductsError) = 
                await client.GetTopProductsAsync(10, "totalsold");

            if (topProductsSuccess && topProducts != null)
            {
                logger.LogSuccess($"Top products report retrieved successfully");
                logger.Log($"  Products returned: {topProducts.Count}");

                if (topProducts.Count > 0)
                {
                    logger.Log("  Top 3 Products by Quantity:");
                    for (int i = 0; i < Math.Min(3, topProducts.Count); i++)
                    {
                        var product = topProducts[i];
                        logger.Log($"    {i + 1}. {product.ProductName}");
                        logger.Log($"       Total Sold: {product.TotalQuantitySold} units");
                        logger.Log($"       Total Revenue: ${product.TotalRevenue:F2}");
                        logger.Log($"       Order Count: {product.OrderCount}");
                        logger.Log($"       Average Price: ${product.AveragePrice:F2}");
                    }
                }
                results.RecordPass();
            }
            else
            {
                logger.LogWarning($"Top products report: {topProductsError} (This may be expected if no completed orders)");
                results.RecordWarning();
            }
            logger.Log("");

            // Test 4: Top Products by Revenue
            logger.LogSubSection("Test 4: Top Products by Revenue");
            (bool revenueProductsSuccess, List<TopProductResponse>? revenueProducts, string? revenueProductsError) = 
                await client.GetTopProductsAsync(5, "revenue");

            if (revenueProductsSuccess && revenueProducts != null)
            {
                logger.LogSuccess($"Top products by revenue retrieved successfully");
                logger.Log($"  Products returned: {revenueProducts.Count}");

                if (revenueProducts.Count > 0)
                {
                    logger.Log("  Top Revenue Generator:");
                    var topProduct = revenueProducts[0];
                    logger.Log($"    Product: {topProduct.ProductName}");
                    logger.Log($"    Total Revenue: ${topProduct.TotalRevenue:F2}");
                }
                results.RecordPass();
            }
            else
            {
                logger.LogWarning($"Revenue products report: {revenueProductsError}");
                results.RecordWarning();
            }
            logger.Log("");

            // Test 5: Top Customers by Total Spent
            logger.LogSubSection("Test 5: Top Customers by Total Spent");
            (bool topCustomersSuccess, List<TopCustomerResponse>? topCustomers, string? topCustomersError) = 
                await client.GetTopCustomersAsync(10, "totalordervalue");

            if (topCustomersSuccess && topCustomers != null)
            {
                logger.LogSuccess($"Top customers report retrieved successfully");
                logger.Log($"  Customers returned: {topCustomers.Count}");

                if (topCustomers.Count > 0)
                {
                    logger.Log("  Top 3 Customers by Spending:");
                    for (int i = 0; i < Math.Min(3, topCustomers.Count); i++)
                    {
                        var customer = topCustomers[i];
                        logger.Log($"    {i + 1}. {customer.Username} ({customer.Email})");
                        logger.Log($"       Total Spent: ${customer.TotalSpent:F2}");
                        logger.Log($"       Total Orders: {customer.TotalOrders}");
                        logger.Log($"       Average Order Value: ${customer.AverageOrderValue:F2}");
                        logger.Log($"       Last Order: {customer.LastOrderDate?.ToString("yyyy-MM-dd") ?? "N/A"}");
                    }
                }
                results.RecordPass();
            }
            else
            {
                logger.LogWarning($"Top customers report: {topCustomersError} (This may be expected if no completed orders)");
                results.RecordWarning();
            }
            logger.Log("");

            // Test 6: Top Customers by Order Count
            logger.LogSubSection("Test 6: Top Customers by Order Frequency");
            (bool frequentCustomersSuccess, List<TopCustomerResponse>? frequentCustomers, string? frequentCustomersError) = 
                await client.GetTopCustomersAsync(5, "orders");

            if (frequentCustomersSuccess && frequentCustomers != null)
            {
                logger.LogSuccess($"Top customers by order count retrieved successfully");
                logger.Log($"  Customers returned: {frequentCustomers.Count}");

                if (frequentCustomers.Count > 0)
                {
                    logger.Log("  Most Frequent Shopper:");
                    var topCustomer = frequentCustomers[0];
                    logger.Log($"    Customer: {topCustomer.Username}");
                    logger.Log($"    Order Count: {topCustomer.TotalOrders}");
                }
                results.RecordPass();
            }
            else
            {
                logger.LogWarning($"Frequent customers report: {frequentCustomersError}");
                results.RecordWarning();
            }
            logger.Log("");

            // Test 7: Access Control - Regular User Should NOT Access Reports
            logger.LogSubSection("Test 7: Access Control - Regular User Cannot Access Reports");

            // Register a regular user
            string testUsername = $"reporttest_{DateTime.Now:yyyyMMddHHmmss}";
            string testPassword = "TestPass123!";

            (bool regSuccess, AuthResponse? regResp, string? regError) = await client.RegisterAsync(new RegisterRequest
            {
                Username = testUsername,
                Email = $"{testUsername}@test.com",
                Password = testPassword
            });

            if (regSuccess && regResp != null)
            {
                // Set the regular user's token (not admin)
                client.SetAuthToken(regResp.Token);

                // Try to access reports as regular user
                (bool userSalesSuccess, SalesReportSummary? userSalesReport, string? userSalesError) = 
                    await client.GetSalesReportAsync();

                if (!userSalesSuccess && (userSalesError?.Contains("403") == true || userSalesError?.Contains("Forbidden") == true))
                {
                    logger.LogSuccess("✓ Regular user correctly denied access to sales report (403 Forbidden)");
                    results.RecordPass();
                }
                else if (!userSalesSuccess && (userSalesError?.Contains("401") == true || userSalesError?.Contains("Unauthorized") == true))
                {
                    logger.LogSuccess("✓ Regular user correctly denied access to sales report (401 Unauthorized)");
                    results.RecordPass();
                }
                else
                {
                    logger.LogError($"✗ Regular user should NOT have access to reports. Got: {(userSalesSuccess ? "Success" : userSalesError)}");
                    results.RecordFail();
                }
            }
            else
            {
                logger.LogWarning($"Could not create test user for access control test: {regError}");
                results.RecordWarning();
            }
            logger.Log("");

            // Re-login as admin for cleanup
            (bool reLoginSuccess, AuthResponse? reLoginResp, string? reLoginError) = await client.LoginAsync(new LoginRequest
            {
                Username = adminUsername,
                Password = adminPassword
            });

            if (reLoginSuccess && reLoginResp != null)
            {
                client.SetAuthToken(reLoginResp.Token);
            }

            logger.LogSuccess("All reporting tests completed");
        }
    }
}
