using System;
using System.ComponentModel.DataAnnotations;

namespace HaparootSpaceDataLayer.Entities
{
    public enum CollabKind
    {
        Baker = 0,
        Artist = 1,
        Brand = 2,
        Other = 3
    }

    // "بیا با هپروت همکاری کنیم" form on the home page.
    public class CollabRequest
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        public CollabKind Kind { get; set; } = CollabKind.Other;

        [Required]
        [MaxLength(1000)]
        public string Message { get; set; } = string.Empty;

        [MaxLength(45)]
        public string? SenderIp { get; set; }

        public bool IsRead { get; set; }

        public bool IsDeleted { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
