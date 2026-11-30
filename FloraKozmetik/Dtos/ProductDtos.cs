namespace FloraKozmetik.Dtos
{
    // API'nin dışarıya döndüğü ürün verisi.
    // Entity'yi (Product) doğrudan dönmüyoruz: navigation property'ler (OrderItems, Favorites...)
    // gereksiz veri ve döngüsel referans hatası (JSON cycle) yaratır, ayrıca veritabanı yapımızı dışarı açar.
    public class ProductListItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal? OriginalPrice { get; set; }
        public int? DiscountPercent { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
    }

    public class ProductDetailDto : ProductListItemDto
    {
        public string Description { get; set; } = string.Empty;
        public int Stock { get; set; }
        public List<ProductListItemDto> Related { get; set; } = new();
    }

    // Sayfalı liste cevabı: ürünlerin yanında toplam sayı ve sayfa bilgisini de döner,
    // böylece istemci (mobil uygulama, frontend) sayfalama yapabilir.
    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
    }
}
