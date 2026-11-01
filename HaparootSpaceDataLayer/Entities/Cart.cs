using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace HaparootSpaceDataLayer.Entities
{
    public class Cart
    {
        [Key]
        public int Id { get; set; }

        
        [Required]
        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;


        public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsCheckedOut { get; set; } = false;


        [NotMapped]
        public decimal TotalPrice => Items.Sum(i => i.LineTotal);
    }
}
