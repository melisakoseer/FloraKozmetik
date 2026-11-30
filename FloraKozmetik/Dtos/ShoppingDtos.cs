using System.ComponentModel.DataAnnotations;

namespace FloraKozmetik.Dtos
{
    // ---------- SEPET ----------

    public class CartItemDto
    {
        public int Id { get; set; }               // sepet satırının id'si (güncelleme/silme için)
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal Subtotal { get; set; }     // UnitPrice * Quantity
    }

    public class CartDto
    {
        public List<CartItemDto> Items { get; set; } = new();
        public int TotalQuantity { get; set; }
        public decimal Total { get; set; }
    }

    public class AddCartItemRequest
    {
        [Range(1, int.MaxValue)]
        public int ProductId { get; set; }

        // Sitede adet kontrolü yoktu; API'de 1–20 arası zorunlu (negatif adet gönderilemez).
        [Range(1, 20)]
        public int Quantity { get; set; } = 1;
    }

    public class UpdateCartItemRequest
    {
        // 0 gönderilirse ürün sepetten çıkarılır (sitedeki "-" butonu gibi).
        [Range(0, 20)]
        public int Quantity { get; set; }
    }

    // ---------- FAVORİLER ----------

    public class FavoriteDto
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public DateTime AddedAt { get; set; }
    }

    // ---------- SİPARİŞLER ----------

    public class NewAddressRequest
    {
        [StringLength(50)]
        public string? Title { get; set; }        // doluysa adres kullanıcının adreslerine de kaydedilir

        [Required, StringLength(200)]
        public string FullName { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string Phone { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string City { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string District { get; set; } = string.Empty;

        [Required, StringLength(500)]
        public string FullAddress { get; set; } = string.Empty;
    }

    public class CreateOrderRequest
    {
        // Ya kayıtlı bir adresin id'si ya da yeni adres gönderilir.
        public int? AddressId { get; set; }
        public NewAddressRequest? NewAddress { get; set; }

        [StringLength(50)]
        public string? CouponCode { get; set; }

        [StringLength(50)]
        public string? PaymentMethod { get; set; }
    }

    public class OrderItemDto
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string ProductImage { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Subtotal { get; set; }
    }

    public class OrderSummaryDto
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal TotalAmount { get; set; }
        public int ItemCount { get; set; }
    }

    public class OrderDetailDto : OrderSummaryDto
    {
        public string ShippingAddress { get; set; } = string.Empty;
        public decimal DiscountAmount { get; set; }
        public string CouponCode { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public List<OrderItemDto> Items { get; set; } = new();
    }
}
