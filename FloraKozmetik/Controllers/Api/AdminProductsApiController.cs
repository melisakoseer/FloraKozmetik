using FloraKozmetik.Data;
using FloraKozmetik.Dtos;
using FloraKozmetik.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FloraKozmetik.Controllers.Api
{
    // Base class'taki [Authorize] "giriş yapmış olmalı" der; buradaki ise ek olarak "Admin rolünde olmalı" der.
    // İki attribute birlikte uygulanır (VE mantığı). Rol, token'daki role claim'inden okunur (TokenService).
    // Normal kullanıcı token'ıyla gelinirse 403 Forbidden, token yoksa 401 Unauthorized döner.
    [Route("api/admin/products")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme, Roles = "Admin")]
    public class AdminProductsApiController : AuthorizedApiController
    {
        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxImageBytes = 2 * 1024 * 1024; // 2 MB

        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public AdminProductsApiController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET api/admin/products?category=beauty&search=ruj&onlyActive=false
        // Müşteri listesinden farkı: pasif ve stoğu bitmiş ürünler de gelir.
        [HttpGet]
        public async Task<ActionResult<List<AdminProductDto>>> GetProducts(
            [FromQuery] string? category = null,
            [FromQuery] string? search = null,
            [FromQuery] bool onlyActive = false)
        {
            var query = _context.Products.AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(category)) query = query.Where(p => p.Category == category);
            if (!string.IsNullOrWhiteSpace(search)) query = query.Where(p => p.Name.Contains(search) || p.Brand.Contains(search));
            if (onlyActive) query = query.Where(p => p.IsActive);

            var products = await query
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => ToDto(p))
                .ToListAsync();

            return Ok(products);
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(AdminProductDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AdminProductDto>> GetProduct(int id)
        {
            var product = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            return product == null ? NotFound() : Ok(ToDto(product));
        }

        // POST api/admin/products
        [HttpPost]
        [ProducesResponseType(typeof(AdminProductDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<AdminProductDto>> Create(ProductUpsertRequest request)
        {
            var product = new Product { CreatedAt = DateTime.Now };
            Apply(request, product);

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, ToDto(product));
        }

        // PUT api/admin/products/5 — ürünün tamamını günceller (gönderilmeyen alanlar varsayılan değere döner)
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(AdminProductDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AdminProductDto>> Update(int id, ProductUpsertRequest request)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            Apply(request, product);
            await _context.SaveChangesAsync();
            return Ok(ToDto(product));
        }

        // PATCH api/admin/products/5/stock — sadece stoğu değiştirir.
        // PUT tüm kaynağı değiştirir; PATCH ise bir kısmını. Stok sık değiştiği için ayrı ve küçük bir endpoint.
        [HttpPatch("{id:int}/stock")]
        [ProducesResponseType(typeof(AdminProductDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AdminProductDto>> UpdateStock(int id, UpdateStockRequest request)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            product.Stock = request.Stock;
            await _context.SaveChangesAsync();
            return Ok(ToDto(product));
        }

        // POST api/admin/products/5/image — görsel yükler (multipart/form-data)
        [HttpPost("{id:int}/image")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(typeof(AdminProductDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<AdminProductDto>> UploadImage(int id, IFormFile file)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            // Sitede eksikti: dosya türü ve boyutu kontrol edilmiyordu.
            // wwwroot altındaki dosyalar herkese açık sunulur; .html veya .exe yüklenebilseydi
            // saldırgan sitenin adresinden zararlı içerik yayınlayabilirdi.
            if (file.Length == 0 || file.Length > MaxImageBytes)
                return BadRequest(new { message = "Dosya boş olamaz ve 2 MB'tan büyük olamaz." });

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedImageExtensions.Contains(extension))
                return BadRequest(new { message = $"İzin verilen türler: {string.Join(", ", AllowedImageExtensions)}" });

            // Dosya adını kullanıcıdan almıyoruz (../../ gibi yol hilelerine karşı); rastgele GUID üretiyoruz.
            var uploadsDir = Path.Combine(_env.WebRootPath, "uploads");
            Directory.CreateDirectory(uploadsDir);
            var fileName = $"{Guid.NewGuid()}{extension}";

            await using (var stream = System.IO.File.Create(Path.Combine(uploadsDir, fileName)))
            {
                await file.CopyToAsync(stream);
            }

            product.ImageUrl = "/uploads/" + fileName;
            await _context.SaveChangesAsync();
            return Ok(ToDto(product));
        }

        // DELETE api/admin/products/5               -> pasife alır (soft delete), geri alınabilir
        // DELETE api/admin/products/5?permanent=true -> kalıcı siler, ama sadece hiç siparişi yoksa
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Delete(int id, [FromQuery] bool permanent = false)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            if (!permanent)
            {
                product.IsActive = false;
                await _context.SaveChangesAsync();
                return NoContent();
            }

            // Sitedeki kalıcı silmede sorun: OrderItem -> Product ilişkisi "cascade delete".
            // Ürün silinince o ürünün geçtiği sipariş kalemleri de silinir ve sipariş geçmişi bozulur.
            // Bu yüzden siparişi olan ürünü kalıcı silmeyi reddediyoruz; 409 Conflict = "mevcut durumla çakışıyor".
            var hasOrders = await _context.OrderItems.AnyAsync(i => i.ProductId == id);
            if (hasOrders)
                return Conflict(new { message = "Bu ürün siparişlerde geçtiği için kalıcı silinemez. Pasife alabilirsiniz." });

            _context.Products.Remove(product); // sepet ve favori satırları cascade ile silinir, bu istenen davranış
            await _context.SaveChangesAsync();
            return NoContent();
        }

        private static void Apply(ProductUpsertRequest request, Product product)
        {
            product.Name = request.Name;
            product.Description = request.Description;
            product.Price = request.Price;
            product.OriginalPrice = request.OriginalPrice;
            product.Category = request.Category;
            product.Brand = request.Brand;
            product.Stock = request.Stock;
            product.ImageUrl = request.ImageUrl;
            product.IsActive = request.IsActive;
        }

        private static AdminProductDto ToDto(Product p) => new()
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            Category = p.Category,
            Brand = p.Brand,
            Price = p.Price,
            OriginalPrice = p.OriginalPrice,
            Stock = p.Stock,
            ImageUrl = p.ImageUrl,
            IsActive = p.IsActive,
            CreatedAt = p.CreatedAt
        };
    }
}
