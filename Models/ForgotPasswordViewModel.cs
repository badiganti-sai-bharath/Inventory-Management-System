using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models
{
    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "Email address is required.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [Display(Name = "Registered Email")]
        public string Email { get; set; } = string.Empty;
    }
}