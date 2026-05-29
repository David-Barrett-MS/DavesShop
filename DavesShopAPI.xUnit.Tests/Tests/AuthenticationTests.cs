using DavesShopAPI.xUnit.Tests.Models;
using DavesShopAPI.xUnit.Tests.Services;
using DavesShopAPI.xUnit.Tests.Utils;
using Xunit.Abstractions;

namespace DavesShopAPI.xUnit.Tests.Tests
{
    /// <summary>
    /// Tests for user authentication and registration
    /// </summary>
    [Collection("API Integration Tests")]
    public class AuthenticationTests : IAsyncLifetime
    {
        private readonly ApiTestFixture _fixture;
        private readonly ITestOutputHelper _output;
        private readonly ShopApiClient _client;
        private readonly TestLogger _logger;
        private int? _testUserId;
        private string? _testUsername;

        public AuthenticationTests(ApiTestFixture fixture, ITestOutputHelper output)
        {
            _fixture = fixture;
            _output = output;
            _logger = fixture.Logger;
            _client = new ShopApiClient(fixture.BaseUrl, _logger);
        }

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            // Cleanup: Delete test user if created
            if (_testUserId.HasValue && !string.IsNullOrEmpty(_fixture.AdminUsername) && !string.IsNullOrEmpty(_fixture.AdminPassword))
            {
                var adminClient = new ShopApiClient(_fixture.BaseUrl, _logger);
                var (loginSuccess, authResponse, _) = await adminClient.LoginAsync(new LoginRequest
                {
                    Username = _fixture.AdminUsername,
                    Password = _fixture.AdminPassword
                });

                if (loginSuccess && authResponse != null)
                {
                    adminClient.SetAuthToken(authResponse.Token);
                    await adminClient.DeleteUserAsync(_testUserId.Value);
                    _logger.Log($"Cleanup: Deleted test user ID {_testUserId.Value}");
                }
            }
        }

        [Fact]
        public async Task RegisterUser_WithValidData_ShouldSucceed()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: User Registration");
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            _testUsername = $"xunit_testuser_{timestamp}";
            string email = $"xunit_testuser_{timestamp}@example.com";
            string password = "TestPassword123!";

            var request = new RegisterRequest
            {
                Username = _testUsername,
                Email = email,
                Password = password
            };

            // Act
            (bool success, AuthResponse? authResponse, string? error) = await _client.RegisterAsync(request);

            // Assert
            Assert.True(success, $"Registration failed: {error}");
            Assert.NotNull(authResponse);
            Assert.Equal(_testUsername, authResponse.Username);
            Assert.Equal(email, authResponse.Email);
            Assert.NotNull(authResponse.Token);
            
            _testUserId = authResponse.UserId;
            _fixture.CreatedUserIds.Add(_testUserId.Value);

            _logger.LogSuccess("User registered successfully");
            _output.WriteLine($"User ID: {authResponse.UserId}");
            _output.WriteLine($"Username: {authResponse.Username}");
            _output.WriteLine($"Roles: {string.Join(", ", authResponse.Roles)}");

            // Logout after registration
            if (!string.IsNullOrEmpty(authResponse.Token))
            {
                _client.SetAuthToken(authResponse.Token);
                await _client.LogoutAsync(authResponse.UserId);
                _client.ClearAuthToken();
            }
        }

        [Fact]
        public async Task LoginUser_WithValidCredentials_ShouldSucceed()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange - First register a user
            string timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string username = $"xunit_logintest_{timestamp}";
            string email = $"xunit_logintest_{timestamp}@example.com";
            string password = "TestPassword123!";

            var registerRequest = new RegisterRequest
            {
                Username = username,
                Email = email,
                Password = password
            };

            var (regSuccess, regResponse, regError) = await _client.RegisterAsync(registerRequest);
            Assert.True(regSuccess, $"Registration failed: {regError}");
            
            if (regResponse != null)
            {
                _testUserId = regResponse.UserId;
                _fixture.CreatedUserIds.Add(_testUserId.Value);
                
                // Logout after registration
                _client.SetAuthToken(regResponse.Token);
                await _client.LogoutAsync(regResponse.UserId);
                _client.ClearAuthToken();
            }

            _logger.LogSubSection("Test: User Login");

            // Act - Login with the registered credentials
            var loginRequest = new LoginRequest
            {
                Username = username,
                Password = password
            };

            (bool success, AuthResponse? authResponse, string? error) = await _client.LoginAsync(loginRequest);

            // Assert
            Assert.True(success, $"Login failed: {error}");
            Assert.NotNull(authResponse);
            Assert.Equal(username, authResponse.Username);
            Assert.NotNull(authResponse.Token);

            _logger.LogSuccess("User logged in successfully");
            _output.WriteLine($"User ID: {authResponse.UserId}");
            _output.WriteLine($"Username: {authResponse.Username}");

            // Cleanup - Logout
            _client.SetAuthToken(authResponse.Token);
            await _client.LogoutAsync(authResponse.UserId);
            _client.ClearAuthToken();
        }

        [Fact]
        public async Task LoginUser_WithInvalidCredentials_ShouldFail()
        {
            // Skip if API is not available
            if (!_fixture.IsApiAvailable) { _output.WriteLine("SKIPPED: API is not running"); return; }

            // Arrange
            _logger.LogSubSection("Test: User Login with Invalid Credentials");
            var loginRequest = new LoginRequest
            {
                Username = "nonexistentuser",
                Password = "wrongpassword"
            };

            // Act
            (bool success, AuthResponse? authResponse, string? error) = await _client.LoginAsync(loginRequest);

            // Assert
            Assert.False(success, "Login should fail with invalid credentials");
            Assert.Null(authResponse);
            _logger.LogSuccess($"Login correctly failed with invalid credentials: {error}");
            _output.WriteLine($"Error received: {error}");
        }
    }
}


