using System;
using System.ComponentModel.DataAnnotations;

namespace HaparootSpaceDataLayer.Entities
{
    // One-time SMS login code. Only a hash of the code is stored.
    public class OtpCode
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(128)]
        public string CodeHash { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }

        public int FailedAttempts { get; set; }

        public bool IsUsed { get; set; }

        [MaxLength(45)]
        public string? RequestIp { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
