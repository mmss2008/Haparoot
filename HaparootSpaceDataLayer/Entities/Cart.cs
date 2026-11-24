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

        // User.Id is a Guid, so the foreign key must be a Guid too.
        [Required]
        public Guid UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;


        public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsCheckedOut { get; set; } = false;


        [NotMapped]
        public decimal TotalPrice => Items.Sum(i => i.LineTotal);

        [NotMapped]
        public int TotalQuantity => Items.Sum(i => i.Quantity);
    }
}
