using DavesShopAPI.Data;
using DavesShopAPI.Interfaces;
using DavesShopAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace DavesShopAPI.Services
{
    public class ProductService : IProductService
    {
        private readonly ShopDbContext _context;

        public ProductService(ShopDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<PublicProductResponse>> GetAllProductsAsync()
        {
            return await _context.Products
                .Where(p => p.DateDeleted == null)
                .Include(p => p.Category)
                .Select(p => new PublicProductResponse
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    ImageUrl = p.ImageUrl,
                    CategoryName = p.Category.Name
                })
                .ToListAsync();
        }

        public async Task<PublicProductResponse?> GetProductByIdAsync(int id)
        {
            PublicProductResponse? product = await _context.Products
                .Where(p => p.Id == id && p.DateDeleted == null)
                .Include(p => p.Category)
                .Select(p => new PublicProductResponse
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    ImageUrl = p.ImageUrl,
                    CategoryName = p.Category.Name
                })
                .FirstOrDefaultAsync();

            return product;
        }

        public async Task<IEnumerable<ProductResponse>> GetAllProductsAdminAsync()
        {
            return await _context.Products
                .Where(p => p.DateDeleted == null)
                .Include(p => p.Category)
                .Select(p => new ProductResponse
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    StockQuantity = p.StockQuantity,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category.Name,
                    ImageUrl = p.ImageUrl,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt
                })
                .ToListAsync();
        }

        public async Task<ProductResponse?> GetProductByIdAdminAsync(int id)
        {
            ProductResponse? product = await _context.Products
                .Where(p => p.Id == id && p.DateDeleted == null)
                .Include(p => p.Category)
                .Select(p => new ProductResponse
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    StockQuantity = p.StockQuantity,
                    CategoryId = p.CategoryId,
                    CategoryName = p.Category.Name,
                    ImageUrl = p.ImageUrl,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt
                })
                .FirstOrDefaultAsync();

            return product;
        }

        public async Task<ProductResponse?> CreateProductAsync(CreateProductRequest request)
        {
            bool categoryExists = await _context.Categories.AnyAsync(c => c.Id == request.CategoryId);
            if (!categoryExists)
            {
                return null;
            }

            Product product = new Product
            {
                Name = request.Name,
                Description = request.Description,
                Price = request.Price,
                StockQuantity = request.StockQuantity,
                CategoryId = request.CategoryId,
                ImageUrl = request.ImageUrl,
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return await GetProductByIdAdminAsync(product.Id);
        }

        public async Task<ProductResponse?> UpdateProductAsync(int id, UpdateProductRequest request)
        {
            Product? product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && p.DateDeleted == null);

            if (product == null)
            {
                return null;
            }

            if (request.CategoryId.HasValue)
            {
                bool categoryExists = await _context.Categories.AnyAsync(c => c.Id == request.CategoryId.Value);
                if (!categoryExists)
                {
                    return null;
                }
                product.CategoryId = request.CategoryId.Value;
            }

            if (request.Name != null)
            {
                product.Name = request.Name;
            }

            if (request.Description != null)
            {
                product.Description = request.Description;
            }

            if (request.Price.HasValue)
            {
                product.Price = request.Price.Value;
            }

            if (request.StockQuantity.HasValue)
            {
                product.StockQuantity = request.StockQuantity.Value;
            }

            if (request.ImageUrl != null)
            {
                product.ImageUrl = request.ImageUrl;
            }

            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return await GetProductByIdAdminAsync(product.Id);
        }

        public async Task<bool> DeleteProductAsync(int id)
        {
            Product? product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && p.DateDeleted == null);

            if (product == null)
            {
                return false;
            }

            product.DateDeleted = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<IEnumerable<Category>> GetAllCategoriesAsync()
        {
            return await _context.Categories.ToListAsync();
        }

        public async Task<Category?> CreateCategoryAsync(CreateCategoryRequest request)
        {
            Category category = new Category
            {
                Name = request.Name,
                Description = request.Description,
                CreatedAt = DateTime.UtcNow
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            return category;
        }

        public async Task<DeleteCategoryResult> DeleteCategoryAsync(int id)
        {
            Category? category = await _context.Categories.FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                return DeleteCategoryResult.NotFound();
            }

            bool hasLiveProducts = await _context.Products.AnyAsync(p => p.CategoryId == id && p.DateDeleted == null);
            if (hasLiveProducts)
            {
                return DeleteCategoryResult.HasProducts();
            }

            var deletedProducts = await _context.Products
                .Where(p => p.CategoryId == id && p.DateDeleted != null)
                .ToListAsync();

            foreach (var product in deletedProducts)
            {
                product.CategoryId = 0;
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            return DeleteCategoryResult.Successful();
        }
    }
}
