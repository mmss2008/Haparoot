using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace HaparootSpaceDataLayer.Entities
{
    public enum ProductGroupType
    {
        CafeProducts = 0,
        AccessoryProducts = 1,
        BakeryProducts = 2
    }

    public class ProductGroup
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public ProductGroupType Name { get; set; }

        [MaxLength(50)]
        public string? DisplayName { get; set; }

        public bool IsDeleted { get; set; }

        public ICollection<Product> Products { get; set; } = new List<Product>();

        public override string ToString() => DisplayName ?? Name.ToString();
    }
}
