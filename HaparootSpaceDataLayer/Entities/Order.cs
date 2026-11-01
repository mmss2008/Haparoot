using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace HaparootSpaceDataLayer.Entities
{
    public enum OrderStatus
    {
        PendingPayment = 0,
        Paid = 1,
        Preparing = 2,
        Ready = 3,
        Completed = 4,
        Cancelled = 5
    }

    public class Order
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }
        public bool IsDeleted { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;

        [Required]
        public OrderStatus Status { get; set; } = OrderStatus.PendingPayment;

        // Frozen line items — unlike Cart, these never change once the order is placed,
        // so order history stays accurate even if product prices change later.
        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

        public ICollection<Payment> Payments { get; set; } = new List<Payment>();

        [NotMapped]
        public decimal TotalPrice => Items.Sum(i => i.LineTotal);

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
