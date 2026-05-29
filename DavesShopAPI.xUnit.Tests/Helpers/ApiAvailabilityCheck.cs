using System.Net.Sockets;

namespace DavesShopAPI.xUnit.Tests.Helpers
{
    /// <summary>
    /// Helper class to check if the API is available before running tests
    /// </summary>
    public static class ApiAvailabilityCheck
    {
        /// <summary>
        /// Checks if the API is reachable at the given base URL
        /// </summary>
        /// <param name="baseUrl">The base URL of the API (e.g., https://localhost:7123)</param>
        /// <returns>True if API is reachable, false otherwise</returns>
        public static async Task<(bool isAvailable, string message)> CheckApiAvailabilityAsync(string baseUrl)
        {
            try
            {
                HttpClient httpClient;

                // Allow self-signed certificates for localhost
                if (baseUrl.Contains("localhost") && baseUrl.StartsWith("https"))
                {
                    var handler = new HttpClientHandler
                    {
                        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                    };
                    httpClient = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(5) };
                }
                else
                {
                    httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
                }

                using (httpClient)
                {
                    var response = await httpClient.GetAsync($"{baseUrl}/api/product");

                    // Consider success (200), unauthorized (401), or forbidden (403) as "available"
                    if (response.IsSuccessStatusCode || 
                        response.StatusCode == System.Net.HttpStatusCode.Unauthorized ||
                        response.StatusCode == System.Net.HttpStatusCode.Forbidden)
                    {
                        return (true, $"API is available at {baseUrl} (Status: {(int)response.StatusCode} {response.StatusCode})");
                    }

                    return (false, $"API returned unexpected status: {(int)response.StatusCode} {response.StatusCode}");
                }
            }
            catch (HttpRequestException ex) when (ex.InnerException is SocketException socketEx)
            {
                // Connection refused - API is not running
                return (false, $"Connection refused: {socketEx.Message}. API is not running at {baseUrl}");
            }
            catch (TaskCanceledException)
            {
                // Timeout - API is not responding
                return (false, $"Request timed out after 5 seconds. API at {baseUrl} is not responding");
            }
            catch (HttpRequestException ex)
            {
                // SSL or other HTTP errors
                return (false, $"HTTP error: {ex.Message}");
            }
            catch (Exception ex)
            {
                // Other errors - log but assume might be available
                return (true, $"Warning: Error checking API ({ex.GetType().Name}: {ex.Message}), assuming available");
            }
        }

        /// <summary>
        /// Checks if the API is reachable (backward compatibility)
        /// </summary>
        public static async Task<bool> IsApiAvailableAsync(string baseUrl)
        {
            var (isAvailable, _) = await CheckApiAvailabilityAsync(baseUrl);
            return isAvailable;
        }

        /// <summary>
        /// Gets a helpful error message when the API is not available
        /// </summary>
        public static string GetNotAvailableMessage(string baseUrl)
        {
            return $"""
                ========================================================================
                API NOT AVAILABLE
                ========================================================================
                
                The API is not running at: {baseUrl}
                
                Integration tests require the API to be running.
                
                TO FIX THIS:
                
                Option 1 - Run API in separate terminal:
                    cd DavesShopAPI
                    dotnet run
                
                Option 2 - Run API from Visual Studio:
                    Right-click DavesShopAPI project → Debug → Start New Instance
                
                Option 3 - Set different API URL:
                    $env:API_BASE_URL="https://your-api-url"
                
                Then run the tests again.
                
                ========================================================================
                """;
        }
    }
}
