using FloraKozmetik.Data;
using FloraKozmetik.Dtos;
using FloraKozmetik.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FloraKozmetik.Controllers.Api
{
    // Sitede tek bir "Toggle" vardı: aynı istek bir ekliyor bir siliyordu.
    // API'de ekleme (PUT) ve silme (DELETE) ayrı. İkisi de "idempotent":
    // aynı isteği 2 kez göndermek 1 kez göndermekle aynı sonucu verir.
    // Mobil uygulamada internet kesilip istek tekrar gönderilirse favori yanlışlıkla silinmez.
    [Route("api/favorites")]
    public class FavoritesApiController : AuthorizedApiController
    {
        private readonly AppDbContext _context;

        public FavoritesApiController(AppDbContext context)
        {
            _context = context;
        }

        // GET api/favorites
        [HttpGet]
        public async Task<ActionResult<List<FavoriteDto>>> GetFavorites()
        {
            var favorites = await _context.Favorites
                .AsNoTracking()
                .Where(f => f.UserId == CurrentUserId)
                .OrderByDescending(f => f.CreatedAt)
                .Select(f => new FavoriteDto
                {
                    ProductId = f.ProductId,
                    Name = f.Product!.Name,
                    Brand = f.Product.Brand,
                    Price = f.Product.Price,
                    ImageUrl = f.Product.ImageUrl,
                    AddedAt = f.CreatedAt
                })
                .ToListAsync();

            return Ok(favorites);
        }

        // PUT api/favorites/5 — ürünü favorilere ekler (zaten ekliyse bir şey değişmez)
        [HttpPut("{productId:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> Add(int productId)
        {
            var productExists = await _context.Products.AnyAsync(p => p.Id == productId && p.IsActive);
            if (!productExists)
                return NotFound(new { message = "Ürün bulunamadı." });

            var alreadyFavorite = await _context.Favorites
                .AnyAsync(f => f.UserId == CurrentUserId && f.ProductId == productId);

            if (!alreadyFavorite)
            {
                _context.Favorites.Add(new Favorite { UserId = CurrentUserId, ProductId = productId });
                await _context.SaveChangesAsync();
            }

            return NoContent();
        }

        // DELETE api/favorites/5 — favorilerden çıkarır (zaten yoksa da 204 döner)
        [HttpDelete("{productId:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Remove(int productId)
        {
            var favorite = await _context.Favorites
                .FirstOrDefaultAsync(f => f.UserId == CurrentUserId && f.ProductId == productId);

            if (favorite != null)
            {
                _context.Favorites.Remove(favorite);
                await _context.SaveChangesAsync();
            }

            return NoContent();
        }
    }
}
