using HaparootSpaceDataLayer.Entities;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace HaparootSpaceDataLayer.DTOs
{
    public class LoginViewModel
    {
        [Required]
        [Phone]
        [Display(Name = "Phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember me")]
        public bool RememberMe { get; set; }
    }
    public class RegisterViewModel
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [Phone]
        [MaxLength(20)]
        [Display(Name = "Phone number")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "The passwords do not match.")]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
    public class RoleEditViewModel
    {
        [Required]
        public int Id { get; set; }

        [Display(Name = "Role")]
        public RoleType Name { get; set; }

        [MaxLength(50)]
        [Display(Name = "Display name")]
        public string? DisplayName { get; set; }
    }
    public class RoleViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Role")]
        public RoleType Name { get; set; }

        [Display(Name = "Display name")]
        public string? DisplayName { get; set; }

        [Display(Name = "Users")]
        public int UsersCount { get; set; }

        // what the UI should show
        public string Title => string.IsNullOrWhiteSpace(DisplayName) ? Name.ToString() : DisplayName;
    }
}
