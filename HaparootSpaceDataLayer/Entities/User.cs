using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace HaparootSpaceDataLayer.Entities
{
    public class User
    {
        [Key]
        public Guid Id { get; set; }
        
        [Required]
        public string? Avatar { get; set; } = "No photo.jpg";
        [Required]
        [MaxLength(4)]
        public string InviteCode { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;


        [Required]
        [Phone]
        [MaxLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;


        [Required]
        public int RoleId { get; set; }

        [ForeignKey(nameof(RoleId))]
        public Role Role { get; set; } = null!;

        
        [Required]
        [MaxLength(255)]
        public string PasswordHash { get; set; } = string.Empty;


        [MaxLength(100)]
        public string? Email { get; set; }


        [MaxLength(300)]
        public string? Address { get; set; }

        [MaxLength(10)]
        public string? PostalCode { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? LastLoginAt { get; set; }

       
        public ICollection<Cart> Carts { get; set; } = new List<Cart>();

        public override string ToString() => $"{Name} ({Role})";
    }
}
