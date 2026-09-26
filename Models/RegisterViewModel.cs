using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "First name is required")]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;


        [Required(ErrorMessage = "Last name is required")]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;


        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Enter a valid email address")]
        public string Email { get; set; } = string.Empty;


        [Required(ErrorMessage = "Username is required")]
        public string Username { get; set; } = string.Empty;


        // Used by Asset Manager/User Management screens.
        // It is NOT displayed on the public registration page.
        [Display(Name = "Role")]
        public int? RoleId { get; set; }


        [Required(ErrorMessage = "Password is required")]
        [MinLength(
            8,
            ErrorMessage = "Password must contain at least 8 characters")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;


        [Required(ErrorMessage = "Confirm password is required")]
        [Compare(
            "Password",
            ErrorMessage = "Passwords do not match")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}