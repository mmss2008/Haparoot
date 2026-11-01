using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace HaparootSpaceDataLayer.Entities
{

    public enum PaymentStatus
    {
        Pending = 0,      // PaymentRequest sent, waiting for user to pay
        AwaitingVerify = 1, // User returned from Zarinpal, callback received, not yet verified
        Success = 2,      // PaymentVerification confirmed it
        Failed = 3,       // Verification failed / bank declined
        Cancelled = 4     // User cancelled on Zarinpal's page (Status=NOK on callback)
    }

    public class Payment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int OrderId { get; set; }

        [ForeignKey(nameof(OrderId))]
        public Order Order { get; set; } = null!;

        [Required]
        [Column(TypeName = "decimal(10,0)")]
        public decimal Amount { get; set; }

        [Required]
        public PaymentStatus Status { get; set; } = PaymentStatus.Pending;


        [MaxLength(64)]
        public string? Authority { get; set; }


        [MaxLength(64)]
        public string? RefId { get; set; }

        [MaxLength(30)]
        public string? MaskedCardNumber { get; set; }

        public int? GatewayResultCode { get; set; }

        [MaxLength(255)]
        public string? Description { get; set; }
        public bool IsDeleted { get; set; }

        public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

        public DateTime? VerifiedAt { get; set; }
    }
}

