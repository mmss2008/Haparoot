using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace HaparootSpaceDataLayer.Entities
{
    public enum RoleType
    {
        RegularUser = 0,
        Admin = 1,
        SuperAdmin = 2
    }

    public class Role
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public RoleType Name { get; set; }
        public bool IsDeleted { get; set; }

        [MaxLength(50)]
        public string? DisplayName { get; set; }

        public ICollection<User> Users { get; set; } = new List<User>();

        public override string ToString() => DisplayName ?? Name.ToString();
    }
}
