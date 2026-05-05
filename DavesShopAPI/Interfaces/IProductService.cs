using DavesShopAPI.Models;

namespace DavesShopAPI.Interfaces
{
    public interface IProductService
    {
        Task<IEnumerable<PublicProductResponse>> GetAllProductsAsync();
        Task<PublicProductResponse?> GetProductByIdAsync(int id);
        Task<IEnumerable<ProductResponse>> GetAllProductsAdminAsync();
        Task<ProductResponse?> GetProductByIdAdminAsync(int id);
        Task<ProductResponse?> CreateProductAsync(CreateProductRequest request);
        Task<ProductResponse?> UpdateProductAsync(int id, UpdateProductRequest request);
        Task<bool> DeleteProductAsync(int id);
        Task<IEnumerable<Category>> GetAllCategoriesAsync();
        Task<Category?> CreateCategoryAsync(CreateCategoryRequest request);
        Task<DeleteCategoryResult> DeleteCategoryAsync(int id);
    }
}
