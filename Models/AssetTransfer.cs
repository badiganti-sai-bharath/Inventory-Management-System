using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models
{
    public class AssetTransfer
    {
        public int Id { get; set; }

        [Required]
        public int AssetId { get; set; }

        public Asset? Asset { get; set; }

        [Required]
        public int FromUserId { get; set; }

        public User? FromUser { get; set; }

        [Required]
        public int ToUserId { get; set; }

        public User? ToUser { get; set; }

        [Required]
        public int TransferredByUserId { get; set; }

        public User? TransferredByUser { get; set; }

        public DateTime TransferDate { get; set; }
            = DateTime.Now;

        [StringLength(500)]
        public string? Remarks { get; set; }
    }
}