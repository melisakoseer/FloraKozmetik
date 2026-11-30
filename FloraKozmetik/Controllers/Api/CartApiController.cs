using FloraKozmetik.Data;
using FloraKozmetik.Dtos;
using FloraKozmetik.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FloraKozmetik.Controllers.Api
{
    // REST tasarımı: sepet bir "kaynak" (resource), satırları da alt kaynak.
    //   GET    api/cart               -> sepeti getir
    //   POST   api/cart/items         -> ürün ekle
    //   PUT    api/cart/items/{id}    -> adedi güncelle
    //   DELETE api/cart/items/{id}    -> satırı sil
    //   DELETE api/cart               -> sepeti boşalt
    // Sitede hepsi POST'tu (Add, Remove, Clear...). API'de işlemi URL'deki fiil değil, HTTP metodu anlatır.
    [Route("api/cart")]
    public class CartApiController : AuthorizedApiController
    {
        private readonly AppDbContext _context;

        public CartApiController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<CartDto>> GetCart()
        {
            return Ok(await BuildCart());
        }

        [HttpPost("items")]
        [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CartDto>> AddItem(AddCartItemRequest request)
        {
            var product = await _context.Products.FindAsync(request.ProductId);
            if (product == null || !product.IsActive)
                return NotFound(new { message = "Ürün bulunamadı." });

            var existing = await _context.CartItems
                .FirstOrDefaultAsync(c => c.UserId == CurrentUserId && c.ProductId == request.ProductId);

            var newQuantity = (existing?.Quantity ?? 0) + request.Quantity;

            // Sitede yoktu: stoktan fazlası sepete eklenemez.
            if (newQuantity > product.Stock)
                return BadRequest(new { message = $"Stokta sadece {product.Stock} adet var." });

            if (existing != null)
                existing.Quantity = newQuantity;  // aynı ürün tekrar eklenirse adet artar (tabloda unique index var)
            else
                _context.CartItems.Add(new CartItem
                {
                    UserId = CurrentUserId,
                    ProductId = request.ProductId,
                    Quantity = request.Quantity
                });

            await _context.SaveChangesAsync();
            return Ok(await BuildCart());
        }

        [HttpPut("items/{id:int}")]
        [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CartDto>> UpdateItem(int id, UpdateCartItemRequest request)
        {
            // "c.UserId == CurrentUserId" şartı kritik: başkasının sepet satırını id ile değiştiremezsin.
            var item = await _context.CartItems
                .Include(c => c.Product)
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == CurrentUserId);

            if (item == null)
                return NotFound(new { message = "Sepet satırı bulunamadı." });

            if (request.Quantity == 0)
            {
                _context.CartItems.Remove(item);
            }
            else
            {
                if (request.Quantity > item.Product!.Stock)
                    return BadRequest(new { message = $"Stokta sadece {item.Product.Stock} adet var." });

                item.Quantity = request.Quantity;
            }

            await _context.SaveChangesAsync();
            return Ok(await BuildCart());
        }

        [HttpDelete("items/{id:int}")]
        [ProducesResponseType(typeof(CartDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CartDto>> RemoveItem(int id)
        {
            var item = await _context.CartItems
                .FirstOrDefaultAsync(c => c.Id == id && c.UserId == CurrentUserId);

            if (item == null)
                return NotFound(new { message = "Sepet satırı bulunamadı." });

            _context.CartItems.Remove(item);
            await _context.SaveChangesAsync();
            return Ok(await BuildCart());
        }

        // 204 No Content: işlem başarılı, dönecek gövde yok.
        [HttpDelete]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Clear()
        {
            var items = await _context.CartItems
                .Where(c => c.UserId == CurrentUserId)
                .ToListAsync();

            _context.CartItems.RemoveRange(items);
            await _context.SaveChangesAsync();
            return NoContent();
        }

        // Her işlemden sonra sepetin son halini döndürürüz; istemci ayrıca GET atmak zorunda kalmaz.
        private async Task<CartDto> BuildCart()
        {
            var items = await _context.CartItems
                .AsNoTracking()
                .Where(c => c.UserId == CurrentUserId)
                .OrderBy(c => c.CreatedAt)
                .Select(c => new CartItemDto
                {
                    Id = c.Id,
                    ProductId = c.ProductId,
                    Name = c.Product!.Name,
                    ImageUrl = c.Product.ImageUrl,
                    UnitPrice = c.Product.Price,
                    Quantity = c.Quantity,
                    Subtotal = c.Product.Price * c.Quantity
                })
                .ToListAsync();

            return new CartDto
            {
                Items = items,
                TotalQuantity = items.Sum(i => i.Quantity),
                Total = items.Sum(i => i.Subtotal)
            };
        }
    }
}
