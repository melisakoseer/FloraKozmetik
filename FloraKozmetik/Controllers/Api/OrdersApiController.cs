using FloraKozmetik.Data;
using FloraKozmetik.Dtos;
using FloraKozmetik.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FloraKozmetik.Controllers.Api
{
    [Route("api/orders")]
    public class OrdersApiController : AuthorizedApiController
    {
        private const string CouponCode = "FLORA15";
        private const decimal CouponRate = 0.15m;
        private const string StatusPending = "Bekliyor";
        private const string StatusCancelled = "İptal";

        private readonly AppDbContext _context;

        public OrdersApiController(AppDbContext context)
        {
            _context = context;
        }

        // GET api/orders — kullanıcının siparişleri, en yeni önce
        [HttpGet]
        public async Task<ActionResult<List<OrderSummaryDto>>> GetOrders()
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .Where(o => o.UserId == CurrentUserId)
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => new OrderSummaryDto
                {
                    Id = o.Id,
                    CreatedAt = o.CreatedAt,
                    Status = o.Status,
                    TotalAmount = o.TotalAmount,
                    ItemCount = o.OrderItems.Sum(i => i.Quantity)
                })
                .ToListAsync();

            return Ok(orders);
        }

        // GET api/orders/5
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<OrderDetailDto>> GetOrder(int id)
        {
            // Başkasının siparişi istenirse 403 değil 404 dönüyoruz: o id'de bir sipariş olduğunu bile söylemiyoruz.
            var order = await _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == CurrentUserId);

            if (order == null)
                return NotFound();

            return Ok(ToDetailDto(order));
        }

        // POST api/orders — sepetteki ürünlerden sipariş oluşturur
        [HttpPost]
        [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<OrderDetailDto>> CreateOrder(CreateOrderRequest request)
        {
            var cartItems = await _context.CartItems
                .Include(c => c.Product)
                .Where(c => c.UserId == CurrentUserId)
                .ToListAsync();

            if (cartItems.Count == 0)
                return BadRequest(new { message = "Sepetiniz boş." });

            // 1) Adres
            string shippingAddress;
            if (request.AddressId.HasValue)
            {
                // Sitede eksikti: adresin bu kullanıcıya ait olduğunu kontrol ediyoruz.
                // Yoksa biri başka kullanıcının adres id'sini göndererek onun adresini görebilirdi (IDOR açığı).
                var address = await _context.Addresses
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.Id == request.AddressId.Value && a.UserId == CurrentUserId);

                if (address == null)
                    return BadRequest(new { message = "Adres bulunamadı." });

                shippingAddress = FormatAddress(address.FullName, address.FullAddress, address.District, address.City, address.Phone);
            }
            else if (request.NewAddress != null)
            {
                var a = request.NewAddress;
                shippingAddress = FormatAddress(a.FullName, a.FullAddress, a.District, a.City, a.Phone);

                if (!string.IsNullOrWhiteSpace(a.Title))
                {
                    _context.Addresses.Add(new Address
                    {
                        UserId = CurrentUserId,
                        Title = a.Title,
                        FullName = a.FullName,
                        Phone = a.Phone,
                        City = a.City,
                        District = a.District,
                        FullAddress = a.FullAddress
                    });
                }
            }
            else
            {
                return BadRequest(new { message = "AddressId veya NewAddress gönderilmelidir." });
            }

            // 2) Stok kontrolü — sipariş oluşturmadan ÖNCE.
            // Sitede sipariş önce kaydediliyor, stok sonra kontrol ediliyordu; stok yetmezse
            // veritabanında ürünsüz boş bir sipariş kalıyordu.
            var outOfStock = cartItems
                .Where(c => !c.Product!.IsActive || c.Product.Stock < c.Quantity)
                .Select(c => c.Product!.Name)
                .ToList();

            if (outOfStock.Count > 0)
                return BadRequest(new { message = "Yeterli stok yok.", products = outOfStock });

            // 3) Tutar ve kupon
            var subtotal = cartItems.Sum(c => c.Product!.Price * c.Quantity);
            decimal discount = 0;
            var appliedCoupon = string.Empty;

            if (!string.IsNullOrWhiteSpace(request.CouponCode))
            {
                // Sitede geçersiz kupon sessizce yok sayılıyordu; API'de istemciye söylüyoruz.
                if (!string.Equals(request.CouponCode, CouponCode, StringComparison.OrdinalIgnoreCase))
                    return BadRequest(new { message = "Geçersiz kupon kodu." });

                var alreadyUsed = await _context.Orders.AnyAsync(o =>
                    o.UserId == CurrentUserId && o.CouponCode == CouponCode && o.Status != StatusCancelled);

                if (alreadyUsed)
                    return BadRequest(new { message = "Bu kuponu daha önce kullandınız." });

                discount = Math.Round(subtotal * CouponRate, 2);
                appliedCoupon = CouponCode;
            }

            // 4) Siparişi, kalemleri, stok düşüşünü ve sepet temizliğini hazırla
            var order = new Order
            {
                UserId = CurrentUserId,
                ShippingAddress = shippingAddress,
                TotalAmount = subtotal - discount,
                DiscountAmount = discount,
                CouponCode = appliedCoupon,
                Status = StatusPending,
                PaymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Kredi Kartı" : request.PaymentMethod,
                CreatedAt = DateTime.Now
            };

            foreach (var item in cartItems)
            {
                var product = item.Product!;

                // Kalemleri navigation üzerinden ekliyoruz; EF, OrderId'yi kayıt sırasında kendisi doldurur.
                order.OrderItems.Add(new OrderItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,     // sipariş anındaki ad ve fiyat saklanır (snapshot),
                    ProductImage = product.ImageUrl, // ürün sonradan değişse de sipariş geçmişi bozulmaz
                    Quantity = item.Quantity,
                    UnitPrice = product.Price
                });

                product.Stock -= item.Quantity;
                if (product.Stock <= 0)
                    product.IsActive = false;       // sitedeki kural: stok bitince ürün yayından kalkar
            }

            _context.Orders.Add(order);
            _context.CartItems.RemoveRange(cartItems);

            // 5) TEK SaveChangesAsync: EF bütün değişiklikleri tek bir veritabanı transaction'ı içinde yazar.
            // Ya hepsi (sipariş + kalemler + stok + sepet + adres) kaydedilir ya da hiçbiri.
            // Sitede iki ayrı SaveChanges vardı; arada hata olursa veri yarım kalabiliyordu.
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, ToDetailDto(order));
        }

        // POST api/orders/5/cancel
        // "İptal" bir durum değişikliği (kaydı silmiyoruz), bu yüzden DELETE değil ayrı bir action endpoint'i.
        [HttpPost("{id:int}/cancel")]
        [ProducesResponseType(typeof(OrderDetailDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<OrderDetailDto>> Cancel(int id)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                    .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == CurrentUserId);

            if (order == null)
                return NotFound();

            if (order.Status != StatusPending)
                return BadRequest(new { message = "Sadece 'Bekliyor' durumundaki siparişler iptal edilebilir." });

            order.Status = StatusCancelled;

            // Sitede eksikti: iptal edilen ürünler stoğa geri eklenir.
            foreach (var item in order.OrderItems)
            {
                if (item.Product == null) continue;

                // Stok 0'a düştüğü için otomatik pasife alınan ürün, stok geri gelince tekrar yayına alınır.
                var wasSoldOut = item.Product.Stock <= 0;
                item.Product.Stock += item.Quantity;
                if (wasSoldOut && !item.Product.IsActive)
                    item.Product.IsActive = true;
            }

            await _context.SaveChangesAsync();
            return Ok(ToDetailDto(order));
        }

        // Sitedeki formatın aynısı. Order.ShippingAddress kolonu 500 karakter;
        // uzun adreslerde veritabanı hatası almamak için kesiyoruz.
        private static string FormatAddress(string fullName, string fullAddress, string district, string city, string phone)
        {
            var text = $"{fullName}, {fullAddress}, {district}/{city} - {phone}";
            return text.Length <= 500 ? text : text[..500];
        }

        private static OrderDetailDto ToDetailDto(Order order) => new()
        {
            Id = order.Id,
            CreatedAt = order.CreatedAt,
            Status = order.Status,
            TotalAmount = order.TotalAmount,
            ItemCount = order.OrderItems.Sum(i => i.Quantity),
            ShippingAddress = order.ShippingAddress,
            DiscountAmount = order.DiscountAmount,
            CouponCode = order.CouponCode,
            PaymentMethod = order.PaymentMethod,
            Items = order.OrderItems.Select(i => new OrderItemDto
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                ProductImage = i.ProductImage,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice,
                Subtotal = i.UnitPrice * i.Quantity
            }).ToList()
        };
    }
}
