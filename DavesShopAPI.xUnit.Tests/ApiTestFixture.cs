using DavesShopAPI.xUnit.Tests.Helpers;
using DavesShopAPI.xUnit.Tests.Models;
using DavesShopAPI.xUnit.Tests.Services;
using DavesShopAPI.xUnit.Tests.Utils;
using Xunit.Abstractions;

namespace DavesShopAPI.xUnit.Tests
{
    /// <summary>
    /// Test fixture for API integration tests. Provides shared setup and teardown.
    /// </summary>
    public class ApiTestFixture : IDisposable
    {
        public string BaseUrl { get; set; } = "";
        public string? AdminUsername { get; set; }
        public string? AdminPassword { get; set; }
        public ShopApiClient Client { get; private set; }
        public TestLogger Logger { get; private set; }
        public List<int> CreatedProductIds { get; set; } = new List<int>();
        public List<int> CreatedCategoryIds { get; set; } = new List<int>();
        public List<int> CreatedUserIds { get; set; } = new List<int>();
        public bool IsApiAvailable { get; private set; }

        public ApiTestFixture()
        {
            // Read environment variables or use defaults
            BaseUrl = Environment.GetEnvironmentVariable("API_BASE_URL") ?? "";
            AdminUsername = Environment.GetEnvironmentVariable("ADMIN_USERNAME");
            AdminPassword = Environment.GetEnvironmentVariable("ADMIN_PASSWORD");

            string logFileName = $"xunit_test_log_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
            Logger = new TestLogger(logFileName);
            Client = new ShopApiClient(BaseUrl, Logger);

            Logger.LogSection("xUnit Test Fixture Initialized");
            Logger.Log($"Base URL: {BaseUrl}");
            Logger.Log($"Admin Configured: {!string.IsNullOrEmpty(AdminUsername)}");
            Logger.Log("");

            // Check if API is available with detailed diagnostics
            Logger.Log("Checking API availability...");
            var (isAvailable, message) = ApiAvailabilityCheck.CheckApiAvailabilityAsync(BaseUrl).GetAwaiter().GetResult();
            IsApiAvailable = isAvailable;

            if (!IsApiAvailable)
            {
                Logger.LogError($"API Check Failed: {message}");
                Logger.Log("");
                Logger.Log(ApiAvailabilityCheck.GetNotAvailableMessage(BaseUrl));
                Console.WriteLine($"\n⚠️  API NOT AVAILABLE: {message}\n");
                Console.WriteLine(ApiAvailabilityCheck.GetNotAvailableMessage(BaseUrl));
            }
            else
            {
                Logger.LogSuccess(message);
                Console.WriteLine($"✅ {message}");
            }

            Logger.Log("");
        }

        public void Dispose()
        {
            Logger.LogSection("Test Fixture Cleanup");
            
            // Cleanup will be handled by individual test cleanup methods
            Logger.Flush();
        }
    }

    /// <summary>
    /// Collection definition for tests that share the fixture
    /// </summary>
    [CollectionDefinition("API Integration Tests")]
    public class ApiTestCollection : ICollectionFixture<ApiTestFixture>
    {
        // This class has no code, and is never created. Its purpose is simply
        // to be the place to apply [CollectionDefinition] and all the
        // ICollectionFixture<> interfaces.
    }
}
