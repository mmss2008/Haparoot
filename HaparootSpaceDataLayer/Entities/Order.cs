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

        // User.Id is a Guid, so the foreign key must be a Guid too.
        [Required]
        public Guid UserId { get; set; }
        public bool IsDeleted { get; set; }

        [ForeignKey(nameof(UserId))]
        public User User { get; set; } = null!;

        [Required]
        public OrderStatus Status { get; set; } = OrderStatus.PendingPayment;

        // Short code the customer can quote at the counter / on the phone.
        [Required]
        [MaxLength(12)]
        public string TrackingCode { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? DeliveryAddress { get; set; }

        [MaxLength(300)]
        public string? CustomerNote { get; set; }

        // Frozen line items — unlike Cart, these never change once the order is placed,
        // so order history stays accurate even if product prices change later.
        public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

        public ICollection<Payment> Payments { get; set; } = new List<Payment>();

        [NotMapped]
        public decimal TotalPrice => Items.Sum(i => i.LineTotal);

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }
    }
}
