using System.ComponentModel.DataAnnotations;

namespace FloraKozmetik.Dtos
{
    // Admin, müşterinin göremediği alanları da görür: stok, aktiflik, oluşturulma tarihi.
    public class AdminProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal? OriginalPrice { get; set; }
        public int Stock { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // Ekleme (POST) ve tam güncelleme (PUT) aynı modeli kullanır.
    // IValidatableObject: attribute'larla yazılamayan, birden fazla alana bakan kuralları Validate içinde yazarız.
    public class ProductUpsertRequest : IValidatableObject
    {
        private static readonly string[] ValidCategories = { "skincare", "fragrances", "beauty" };

        [Required, StringLength(200)]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Range(0.01, 1_000_000)]
        public decimal Price { get; set; }

        // İndirim yoksa null. Varsa indirimden önceki fiyat (Price'tan büyük olmalı).
        [Range(0.01, 1_000_000)]
        public decimal? OriginalPrice { get; set; }

        [Required]
        public string Category { get; set; } = string.Empty;

        [StringLength(100)]
        public string Brand { get; set; } = string.Empty;

        [Range(0, 100_000)]
        public int Stock { get; set; }

        [StringLength(500)]
        public string ImageUrl { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!ValidCategories.Contains(Category))
                yield return new ValidationResult(
                    $"Geçersiz kategori. Geçerli değerler: {string.Join(", ", ValidCategories)}",
                    new[] { nameof(Category) });

            if (OriginalPrice.HasValue && OriginalPrice.Value <= Price)
                yield return new ValidationResult(
                    "İndirimli üründe OriginalPrice, Price'tan büyük olmalıdır.",
                    new[] { nameof(OriginalPrice) });
        }
    }

    public class UpdateStockRequest
    {
        [Range(0, 100_000)]
        public int Stock { get; set; }
    }
}
