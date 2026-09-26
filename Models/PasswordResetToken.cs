using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models
{
    public class PasswordResetToken
    {
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        public User? User { get; set; }

        [Required]
        public string CodeHash { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public bool IsUsed { get; set; } = false;
    }
}