using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models
{
    public class ProfileViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Employee ID")]
        public string? EmployeeId { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [StringLength(20)]
        public string? Mobile { get; set; }

        [Required]
        [StringLength(100)]
        public string Username { get; set; } = string.Empty;

        public string? RoleName { get; set; }

        public string? DepartmentName { get; set; }

        public bool IsActive { get; set; }
    }
}