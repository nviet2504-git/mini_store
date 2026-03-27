using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SmartphoneStore.API.Core.Interfaces;
using SmartphoneStore.API.Core.DTOs;

namespace SmartphoneStore.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;
        public ProductsController(IProductService productService) => _productService = productService;

        [HttpGet]
        public async Task<IActionResult> Get(
            [FromQuery] string? name, [FromQuery] string? brand,
            [FromQuery] decimal? priceMin, [FromQuery] decimal? priceMax,
            [FromQuery] string? storage, [FromQuery] string? sort)
        {
            var query = new ProductFilterQuery { Name = name, Brand = brand, PriceMin = priceMin, PriceMax = priceMax, Storage = storage, Sort = sort };
            var hasFilter = name != null || brand != null || priceMin != null || priceMax != null || storage != null || sort != null;
            var products = await _productService.GetAllAsync(hasFilter ? query : null, false);
            return Ok(products);
        }

        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] string q = "")
        {
            if (string.IsNullOrWhiteSpace(q)) return Ok(new List<SearchSuggestionDto>());
            return Ok(await _productService.SearchSuggestionsAsync(q));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var p = await _productService.GetByIdAsync(id);
            return p != null ? Ok(p) : NotFound(new { message = "Product not found." });
        }

        [HttpGet("{id}/related")]
        public async Task<IActionResult> GetRelated(int id) =>
            Ok(await _productService.GetRelatedAsync(id));

        [Authorize(Policy = "AdminOnly")]
        [HttpGet("admin-all")]
        public async Task<IActionResult> GetAdminAll(
            [FromQuery] string? name, [FromQuery] string? brand,
            [FromQuery] decimal? priceMin, [FromQuery] decimal? priceMax,
            [FromQuery] string? storage, [FromQuery] string? sort)
        {
            var query = new ProductFilterQuery { Name = name, Brand = brand, PriceMin = priceMin, PriceMax = priceMax, Storage = storage, Sort = sort };
            return Ok(await _productService.GetAllAsync(query, true));
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpPost("{id}/toggle-visibility")]
        public async Task<IActionResult> Toggle(int id) { await _productService.ToggleVisibilityAsync(id); return Ok(new { message = "Visibility toggled." }); }

        [Authorize(Policy = "AdminOnly")]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateProductRequest request)
        {
            var product = await _productService.AddAsync(request);
            return CreatedAtAction(nameof(Get), new { id = product.Id }, product);
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateProductRequest request)
        {
            await _productService.UpdateAsync(id, request);
            return Ok(new { message = "Product updated." });
        }

        [Authorize(Policy = "AdminOnly")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _productService.DeleteAsync(id);
            return Ok(new { message = "Product deleted (soft)." });
        }
    }
}
