using DavesShopAPI.Models;

namespace DavesShopAPI.Interfaces
{
    public interface IProductService
    {
        Task<IEnumerable<PublicProductResponse>> GetAllProductsAsync();
        Task<PagedResult<PublicProductResponse>> GetAllProductsPagedAsync(int page, int pageSize);
        Task<PublicProductResponse?> GetProductByIdAsync(int id);
        Task<IEnumerable<ProductResponse>> GetAllProductsAdminAsync();
        Task<PagedResult<ProductResponse>> GetAllProductsAdminPagedAsync(int page, int pageSize);
        Task<ProductResponse?> GetProductByIdAdminAsync(int id);
        Task<ProductResponse?> CreateProductAsync(CreateProductRequest request);
        Task<ProductResponse?> UpdateProductAsync(int id, UpdateProductRequest request);
        Task<bool> DeleteProductAsync(int id);
        Task<IEnumerable<Category>> GetAllCategoriesAsync();
        Task<Category?> CreateCategoryAsync(CreateCategoryRequest request);
        Task<DeleteCategoryResult> DeleteCategoryAsync(int id);
        Task<IEnumerable<PublicProductResponse>> SearchProductsAsync(string searchText);
        Task<PagedResult<PublicProductResponse>> SearchProductsPagedAsync(string searchText, int page, int pageSize);
    }
}
