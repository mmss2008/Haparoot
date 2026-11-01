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

        [Required]
        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }
        public bool IsDeleted { get; set; }

        [Required]
        public int ProductGroupId { get; set; }

        [ForeignKey(nameof(ProductGroupId))]
        public ProductGroup ProductGroup { get; set; } = null!;


        public int StockQuantity { get; set; }

        public bool IsAvailable { get; set; } = true;

        [MaxLength(300)]
        public string? ImageUrl { get; set; }

        [MaxLength(30)]
        public string? Sku { get; set; }//stock keeping unit

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }


        public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();

        public override string ToString() => $"{Name} ({Price:C})";

    }
}
