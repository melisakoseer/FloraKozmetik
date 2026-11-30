using FloraKozmetik.Data;
using FloraKozmetik.Dtos;
using FloraKozmetik.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FloraKozmetik.Controllers.Api
{
    // [ApiController]: model doğrulamasını otomatik yapar (geçersiz istekte 400 döner)
    // ve parametrelerin nereden geleceğini (query, body, route) tahmin eder.
    // [Route]: bu controller'daki tüm endpoint'ler "api/products" ile başlar.
    // ControllerBase: View desteği olmayan, sadece API için olan temel sınıf (MVC'deki Controller'ın hafifi).
    [ApiController]
    [Route("api/products")]
    public class ProductsApiController : ControllerBase
    {
        private static readonly string[] ValidCategories = { "skincare", "fragrances", "beauty" };
        private const int MaxPageSize = 50;

        private readonly AppDbContext _context;

        public ProductsApiController(AppDbContext context)
        {
            _context = context;
        }

        // GET api/products?category=skincare&sort=price-asc&minPrice=100&maxPrice=500&page=1&pageSize=6
        // Sitedeki ürün listesiyle aynı kurallar: sadece aktif ve stokta olan ürünler.
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<ProductListItemDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<PagedResult<ProductListItemDto>>> GetProducts(
            [FromQuery] string? category = null,
            [FromQuery] string? sort = null,
            [FromQuery] decimal? minPrice = null,
            [FromQuery] decimal? maxPrice = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 6)
        {
            // Sitede geçersiz kategori sessizce "skincare" yapılıyordu.
            // API'de ise istemciye hatayı açıkça söylüyoruz: 400 Bad Request.
            if (category != null && !ValidCategories.Contains(category))
                return BadRequest($"Geçersiz kategori. Geçerli değerler: {string.Join(", ", ValidCategories)}");

            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 6;
            if (pageSize > MaxPageSize) pageSize = MaxPageSize; // tek istekte binlerce ürün çekilmesin

            var query = _context.Products
                .AsNoTracking() // sadece okuma yapıyoruz, EF'in değişiklik takibine gerek yok (daha hızlı)
                .Where(p => p.IsActive && p.Stock > 0);

            if (category != null) query = query.Where(p => p.Category == category);
            if (minPrice.HasValue) query = query.Where(p => p.Price >= minPrice.Value);
            if (maxPrice.HasValue) query = query.Where(p => p.Price <= maxPrice.Value);

            query = sort switch
            {
                "price-asc" => query.OrderBy(p => p.Price),
                "price-desc" => query.OrderByDescending(p => p.Price),
                _ => query.OrderByDescending(p => p.CreatedAt) // varsayılan: en yeni
            };

            var totalCount = await query.CountAsync();

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => ToListItem(p))
                .ToListAsync();

            return Ok(new PagedResult<ProductListItemDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            });
        }

        // GET api/products/5
        // {id:int} route constraint: "api/products/abc" bu endpoint'e hiç düşmez.
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ProductDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductDetailDto>> GetProduct(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && p.IsActive && p.Stock > 0);

            if (product == null)
                return NotFound(); // 404: pasif veya stokta olmayan ürün de bulunamadı sayılır

            var related = await _context.Products
                .AsNoTracking()
                .Where(p => p.Category == product.Category && p.Id != id && p.IsActive && p.Stock > 0)
                .Take(4)
                .Select(p => ToListItem(p))
                .ToListAsync();

            return Ok(new ProductDetailDto
            {
                Id = product.Id,
                Name = product.Name,
                Brand = product.Brand,
                Category = product.Category,
                Price = product.Price,
                OriginalPrice = product.OriginalPrice,
                DiscountPercent = CalculateDiscount(product.Price, product.OriginalPrice),
                ImageUrl = product.ImageUrl,
                Description = product.Description,
                Stock = product.Stock,
                Related = related
            });
        }

        // GET api/products/deals — indirimdeki ürünler, en yüksek indirim önce (sitedeki Kampanyalar sayfası gibi)
        [HttpGet("deals")]
        [ProducesResponseType(typeof(List<ProductListItemDto>), StatusCodes.Status200OK)]
        public async Task<ActionResult<List<ProductListItemDto>>> GetDeals()
        {
            var deals = await _context.Products
                .AsNoTracking()
                .Where(p => p.IsActive && p.Stock > 0 && p.OriginalPrice != null && p.OriginalPrice > p.Price)
                .OrderByDescending(p => 1 - p.Price / p.OriginalPrice!.Value)
                .Select(p => ToListItem(p))
                .ToListAsync();

            return Ok(deals);
        }

        // Entity -> DTO dönüşümü. Sorgunun en sonundaki Select'te kullanıldığı için EF önce veriyi SQL'den çeker,
        // bu metodu sonra C# tarafında çalıştırır. static olması, EF'in controller örneğini bellekte tutmasını engeller.
        private static ProductListItemDto ToListItem(Product p) => new()
        {
            Id = p.Id,
            Name = p.Name,
            Brand = p.Brand,
            Category = p.Category,
            Price = p.Price,
            OriginalPrice = p.OriginalPrice,
            DiscountPercent = CalculateDiscount(p.Price, p.OriginalPrice),
            ImageUrl = p.ImageUrl
        };

        private static int? CalculateDiscount(decimal price, decimal? originalPrice)
        {
            if (originalPrice == null || originalPrice <= price || originalPrice == 0)
                return null;
            return (int)Math.Round((1 - price / originalPrice.Value) * 100);
        }
    }
}
