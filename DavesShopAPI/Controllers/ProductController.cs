using DavesShopAPI.Interfaces;
using DavesShopAPI.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DavesShopAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductController : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductController(IProductService productService)
        {
            _productService = productService;
        }

        private bool IsAdmin()
        {
            return User.IsInRole("Admin");
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllProducts([FromQuery] int? page, [FromQuery] int? pageSize)
        {
            // Validate and set paging parameters
            int actualPage = page ?? 1;
            int actualPageSize = pageSize ?? 50;

            // Validate page size (max 1000)
            if (actualPageSize > 1000)
            {
                return BadRequest(new { message = "Page size cannot exceed 1000" });
            }

            if (actualPage < 1)
            {
                return BadRequest(new { message = "Page number must be greater than 0" });
            }

            if (actualPageSize < 1)
            {
                return BadRequest(new { message = "Page size must be greater than 0" });
            }

            // Use paging if page or pageSize is specified
            if (page.HasValue || pageSize.HasValue)
            {
                if (IsAdmin())
                {
                    PagedResult<ProductResponse> adminProducts = await _productService.GetAllProductsAdminPagedAsync(actualPage, actualPageSize);
                    return Ok(adminProducts);
                }

                PagedResult<PublicProductResponse> products = await _productService.GetAllProductsPagedAsync(actualPage, actualPageSize);
                return Ok(products);
            }

            // Legacy behavior: return all products if no paging parameters
            if (IsAdmin())
            {
                IEnumerable<ProductResponse> adminProducts = await _productService.GetAllProductsAdminAsync();
                return Ok(adminProducts);
            }

            IEnumerable<PublicProductResponse> allProducts = await _productService.GetAllProductsAsync();
            return Ok(allProducts);
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetProduct(int id)
        {
            if (IsAdmin())
            {
                ProductResponse? adminProduct = await _productService.GetProductByIdAdminAsync(id);

                if (adminProduct == null)
                {
                    return NotFound(new { message = "Product not found" });
                }

                return Ok(adminProduct);
            }

            PublicProductResponse? product = await _productService.GetProductByIdAsync(id);

            if (product == null)
            {
                return NotFound(new { message = "Product not found" });
            }

            return Ok(product);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateProduct([FromBody] CreateProductRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            ProductResponse? product = await _productService.CreateProductAsync(request);

            if (product == null)
            {
                return BadRequest(new { message = "Invalid category ID" });
            }

            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateProduct(int id, [FromBody] UpdateProductRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            ProductResponse? product = await _productService.UpdateProductAsync(id, request);

            if (product == null)
            {
                return NotFound(new { message = "Product not found or invalid category ID" });
            }

            return Ok(product);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            bool result = await _productService.DeleteProductAsync(id);

            if (!result)
            {
                return NotFound(new { message = "Product not found" });
            }

            return Ok(new { message = "Product deleted successfully" });
        }

        [HttpGet("categories")]
        [AllowAnonymous]
        public async Task<IActionResult> GetCategories()
        {
            IEnumerable<Category> categories = await _productService.GetAllCategoriesAsync();
            return Ok(categories);
        }

        [HttpPost("categories")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            Category? category = await _productService.CreateCategoryAsync(request);

            if (category == null)
            {
                return BadRequest(new { message = "Failed to create category" });
            }

            return CreatedAtAction(nameof(GetCategories), new { id = category.Id }, category);
        }

        [HttpDelete("categories/{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            DeleteCategoryResult result = await _productService.DeleteCategoryAsync(id);

            if (!result.Success)
            {
                return result.FailureReason switch
                {
                    DeleteCategoryFailureReason.NotFound => NotFound(new { message = "Category not found" }),
                    DeleteCategoryFailureReason.HasProducts => BadRequest(new { message = "Cannot delete category because it has products associated with it" }),
                    _ => StatusCode(500, new { message = "An unexpected error occurred" })
                };
            }

            return Ok(new { message = "Category deleted successfully" });
        }

        [HttpGet("search")]
        [AllowAnonymous]
        public async Task<IActionResult> SearchProducts(
            [FromQuery(Name = "$text")] string searchText,
            [FromQuery] int? page,
            [FromQuery] int? pageSize)
        {
            if (string.IsNullOrWhiteSpace(searchText))
            {
                return BadRequest(new { message = "Search text is required" });
            }

            // Validate and set paging parameters
            int actualPage = page ?? 1;
            int actualPageSize = pageSize ?? 50;

            // Validate page size (max 1000)
            if (actualPageSize > 1000)
            {
                return BadRequest(new { message = "Page size cannot exceed 1000" });
            }

            if (actualPage < 1)
            {
                return BadRequest(new { message = "Page number must be greater than 0" });
            }

            if (actualPageSize < 1)
            {
                return BadRequest(new { message = "Page size must be greater than 0" });
            }

            // Use paging if page or pageSize is specified
            if (page.HasValue || pageSize.HasValue)
            {
                PagedResult<PublicProductResponse> pagedProducts = await _productService.SearchProductsPagedAsync(searchText, actualPage, actualPageSize);
                return Ok(pagedProducts);
            }

            // Legacy behavior: return all results if no paging parameters
            IEnumerable<PublicProductResponse> products = await _productService.SearchProductsAsync(searchText);
            return Ok(products);
        }
    }
}
