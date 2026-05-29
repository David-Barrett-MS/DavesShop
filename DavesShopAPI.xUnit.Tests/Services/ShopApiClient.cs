using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DavesShopAPI.xUnit.Tests.Models;
using DavesShopAPI.xUnit.Tests.Utils;

namespace DavesShopAPI.xUnit.Tests.Services
{
    public class ShopApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly TestLogger _logger;
        private string? _authToken;
        private List<int> _createdCategoryIds = new List<int>();

        public ShopApiClient(string baseUrl, TestLogger logger)
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(baseUrl)
            };
            _logger = logger;
        }

        public void SetAuthToken(string token)
        {
            _authToken = token;
            _httpClient.DefaultRequestHeaders.Authorization = 
                new AuthenticationHeaderValue("Bearer", token);
        }

        public void ClearAuthToken()
        {
            _authToken = null;
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }

        public void SetCreatedCategoryIds(List<int> categoryIds)
        {
            _createdCategoryIds = categoryIds;
        }

        public List<int> GetCreatedCategoryIds()
        {
            return _createdCategoryIds;
        }

        #region Auth Endpoints

        public async Task<(bool success, AuthResponse? response, string? error)> RegisterAsync(RegisterRequest request)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.PostAsJsonAsync("/api/auth/register", request);
                if (response.IsSuccessStatusCode)
                {
                    AuthResponse? authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>();
                    return (true, authResponse, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, AuthResponse? response, string? error)> LoginAsync(LoginRequest request)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.PostAsJsonAsync("/api/auth/login", request);
                if (response.IsSuccessStatusCode)
                {
                    AuthResponse? authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>();
                    return (true, authResponse, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, string? error)> LogoutAsync(int userId)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.PostAsJsonAsync("/api/auth/logout", userId);
                if (response.IsSuccessStatusCode)
                {
                    return (true, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool success, string? error)> DeleteUserAsync(int userId)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.DeleteAsync($"/api/auth/user/{userId}");
                if (response.IsSuccessStatusCode)
                {
                    return (true, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        #endregion

        #region Product Endpoints

        public async Task<(bool success, List<object>? products, string? error)> GetProductsAsync()
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync("/api/product");
                if (response.IsSuccessStatusCode)
                {
                    string content = await response.Content.ReadAsStringAsync();
                    List<JsonElement>? products = JsonSerializer.Deserialize<List<JsonElement>>(content);
                    return (true, products?.Cast<object>().ToList(), null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, object? product, string? error)> GetProductAsync(int id)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync($"/api/product/{id}");
                if (response.IsSuccessStatusCode)
                {
                    string content = await response.Content.ReadAsStringAsync();
                    JsonElement product = JsonSerializer.Deserialize<JsonElement>(content);
                    return (true, product, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, ProductResponse? product, string? error)> CreateProductAsync(CreateProductRequest request)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.PostAsJsonAsync("/api/product", request);
                if (response.IsSuccessStatusCode)
                {
                    ProductResponse? product = await response.Content.ReadFromJsonAsync<ProductResponse>();
                    return (true, product, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, ProductResponse? product, string? error)> UpdateProductAsync(int id, UpdateProductRequest request)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.PutAsJsonAsync($"/api/product/{id}", request);
                if (response.IsSuccessStatusCode)
                {
                    ProductResponse? product = await response.Content.ReadFromJsonAsync<ProductResponse>();
                    return (true, product, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, string? error)> DeleteProductAsync(int id)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.DeleteAsync($"/api/product/{id}");
                if (response.IsSuccessStatusCode)
                {
                    return (true, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool success, List<Category>? categories, string? error)> GetCategoriesAsync()
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync("/api/product/categories");
                if (response.IsSuccessStatusCode)
                {
                    List<Category>? categories = await response.Content.ReadFromJsonAsync<List<Category>>();
                    return (true, categories, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, Category? category, string? error)> CreateCategoryAsync(CreateCategoryRequest request)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.PostAsJsonAsync("/api/product/categories", request);
                if (response.IsSuccessStatusCode)
                {
                    Category? category = await response.Content.ReadFromJsonAsync<Category>();
                    return (true, category, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, string? error)> DeleteCategoryAsync(int id)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.DeleteAsync($"/api/product/categories/{id}");
                if (response.IsSuccessStatusCode)
                {
                    return (true, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool success, List<PublicProductResponse>? products, string? error)> SearchProductsAsync(string searchText)
        {
            try
            {
                string encodedSearchText = Uri.EscapeDataString(searchText);
                HttpResponseMessage response = await _httpClient.GetAsync($"/api/product/search?$text={encodedSearchText}");
                if (response.IsSuccessStatusCode)
                {
                    List<PublicProductResponse>? products = await response.Content.ReadFromJsonAsync<List<PublicProductResponse>>();
                    return (true, products, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, PagedResult<PublicProductResponse>? products, string? error)> GetProductsPagedAsync(int page, int pageSize)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync($"/api/product?page={page}&pageSize={pageSize}");
                if (response.IsSuccessStatusCode)
                {
                    PagedResult<PublicProductResponse>? products = await response.Content.ReadFromJsonAsync<PagedResult<PublicProductResponse>>();
                    return (true, products, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, PagedResult<ProductResponse>? products, string? error)> GetProductsAdminPagedAsync(int page, int pageSize)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync($"/api/product?page={page}&pageSize={pageSize}");
                if (response.IsSuccessStatusCode)
                {
                    PagedResult<ProductResponse>? products = await response.Content.ReadFromJsonAsync<PagedResult<ProductResponse>>();
                    return (true, products, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, PagedResult<PublicProductResponse>? products, string? error)> SearchProductsPagedAsync(string searchText, int page, int pageSize)
        {
            try
            {
                string encodedSearchText = Uri.EscapeDataString(searchText);
                HttpResponseMessage response = await _httpClient.GetAsync($"/api/product/search?$text={encodedSearchText}&page={page}&pageSize={pageSize}");
                if (response.IsSuccessStatusCode)
                {
                    PagedResult<PublicProductResponse>? products = await response.Content.ReadFromJsonAsync<PagedResult<PublicProductResponse>>();
                    return (true, products, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, List<ProductResponse>? products, string? error)> GetProductsAdminAsync()

        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync("/api/product");
                if (response.IsSuccessStatusCode)
                {
                    List<ProductResponse>? products = await response.Content.ReadFromJsonAsync<List<ProductResponse>>();
                    return (true, products, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, ProductResponse? product, string? error)> GetProductAdminAsync(int id)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync($"/api/product/{id}");
                if (response.IsSuccessStatusCode)
                {
                    ProductResponse? product = await response.Content.ReadFromJsonAsync<ProductResponse>();
                    return (true, product, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        #endregion

        #region Order/Cart Endpoints

        public async Task<(bool success, OrderResponse? cart, string? error)> GetCartAsync()
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync("/api/order/cart");
                if (response.IsSuccessStatusCode)
                {
                    OrderResponse? cart = await response.Content.ReadFromJsonAsync<OrderResponse>();
                    return (true, cart, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, OrderResponse? cart, string? error)> AddToCartAsync(AddToCartRequest request)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.PostAsJsonAsync("/api/order/cart/items", request);
                if (response.IsSuccessStatusCode)
                {
                    OrderResponse? cart = await response.Content.ReadFromJsonAsync<OrderResponse>();
                    return (true, cart, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, string? error)> ClearCartAsync()
        {
            try
            {
                HttpResponseMessage response = await _httpClient.DeleteAsync("/api/order/cart");
                if (response.IsSuccessStatusCode)
                {
                    return (true, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }

        public async Task<(bool success, OrderResponse? order, string? error)> CheckoutAsync(CheckoutRequest request)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.PostAsJsonAsync("/api/order/checkout", request);
                if (response.IsSuccessStatusCode)
                {
                    OrderResponse? order = await response.Content.ReadFromJsonAsync<OrderResponse>();
                    return (true, order, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, List<OrderResponse>? orders, string? error)> GetOrdersAsync()
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync("/api/order");
                if (response.IsSuccessStatusCode)
                {
                    List<OrderResponse>? orders = await response.Content.ReadFromJsonAsync<List<OrderResponse>>();
                    return (true, orders, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, OrderResponse? order, string? error)> GetOrderByIdAsync(int orderId)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync($"/api/order/{orderId}");
                if (response.IsSuccessStatusCode)
                {
                    OrderResponse? order = await response.Content.ReadFromJsonAsync<OrderResponse>();
                    return (true, order, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, List<OrderResponse>? orders, string? error)> GetAllOrdersAdminAsync(bool includeCart = false)
        {
            try
            {
                string url = $"/api/order/admin/all?includeCart={includeCart}";
                HttpResponseMessage response = await _httpClient.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    List<OrderResponse>? orders = await response.Content.ReadFromJsonAsync<List<OrderResponse>>();
                    return (true, orders, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, OrderResponse? order, string? error)> GetOrderByIdAdminAsync(int orderId)
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync($"/api/order/admin/{orderId}");
                if (response.IsSuccessStatusCode)
                {
                    OrderResponse? order = await response.Content.ReadFromJsonAsync<OrderResponse>();
                    return (true, order, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        #endregion

        #region Report Endpoints

        public async Task<(bool success, SalesReportSummary? report, string? error)> GetSalesReportAsync(
            DateTime? fromDate = null, DateTime? toDate = null, string groupBy = "month")
        {
            try
            {
                string queryParams = $"?groupBy={groupBy}";
                if (fromDate.HasValue)
                    queryParams += $"&fromDate={fromDate.Value:yyyy-MM-dd}";
                if (toDate.HasValue)
                    queryParams += $"&toDate={toDate.Value:yyyy-MM-dd}";

                HttpResponseMessage response = await _httpClient.GetAsync($"/api/report/sales{queryParams}");
                if (response.IsSuccessStatusCode)
                {
                    SalesReportSummary? report = await response.Content.ReadFromJsonAsync<SalesReportSummary>();
                    return (true, report, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, List<TopProductResponse>? products, string? error)> GetTopProductsAsync(
            int limit = 10, string orderBy = "totalsold")
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync($"/api/report/products?limit={limit}&orderBy={orderBy}");
                if (response.IsSuccessStatusCode)
                {
                    List<TopProductResponse>? products = await response.Content.ReadFromJsonAsync<List<TopProductResponse>>();
                    return (true, products, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        public async Task<(bool success, List<TopCustomerResponse>? customers, string? error)> GetTopCustomersAsync(
            int limit = 10, string orderBy = "totalordervalue")
        {
            try
            {
                HttpResponseMessage response = await _httpClient.GetAsync($"/api/report/customers?limit={limit}&orderBy={orderBy}");
                if (response.IsSuccessStatusCode)
                {
                    List<TopCustomerResponse>? customers = await response.Content.ReadFromJsonAsync<List<TopCustomerResponse>>();
                    return (true, customers, null);
                }

                string errorContent = await response.Content.ReadAsStringAsync();
                return (false, null, $"Status: {response.StatusCode}, Error: {errorContent}");
            }
            catch (Exception ex)
            {
                return (false, null, ex.Message);
            }
        }

        #endregion
    }
}



