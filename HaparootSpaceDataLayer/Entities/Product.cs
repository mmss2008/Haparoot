using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace HaparootSpaceDataLayer.Entities
{
    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        // Prices are stored in Toman.
        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }

        // Optional second price, e.g. "hot / cold" or "2 pieces / 4 pieces" on the cafe menu.
        [Column(TypeName = "decimal(10,2)")]
        public decimal? SecondaryPrice { get; set; }

        public bool IsDeleted { get; set; }

        [Required]
        public int ProductGroupId { get; set; }

        [ForeignKey(nameof(ProductGroupId))]
        public ProductGroup ProductGroup { get; set; } = null!;


        // Concurrency check: two checkouts racing for the last item cannot both succeed.
        [ConcurrencyCheck]
        public int StockQuantity { get; set; }

        public bool IsAvailable { get; set; } = true;

        // Shown in the "today's picks" sliders on the home page.
        public bool IsFeatured { get; set; }

        [MaxLength(300)]
        public string? ImageUrl { get; set; }

        [MaxLength(30)]
        public string? Sku { get; set; }//stock keeping unit

        #region Cafe menu
        // Top-level tab on the Blazor menu, e.g. "نوشیدنی".
        [MaxLength(40)]
        public string? MenuSection { get; set; }

        // Card inside a tab, e.g. "بر پایه اسپرسو".
        [MaxLength(60)]
        public string? MenuCategory { get; set; }

        public bool IsHot { get; set; }

        public bool IsCold { get; set; }
        #endregion

        public int SortOrder { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }


        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

        public override string ToString() => $"{Name} ({Price:C})";

    }
}
