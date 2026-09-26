using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models
{
    public class AssetAssignment
    {
        public int Id { get; set; }

        public int AssetId { get; set; }

        public Asset? Asset { get; set; }

        public int UserId { get; set; }

        public User? User { get; set; }

        public DateTime AssignmentDate { get; set; }
            = DateTime.Now;

        public DateTime? ReturnDate { get; set; }

        [StringLength(500)]
        public string? Remarks { get; set; }

        public bool IsActive { get; set; } = true;
    }
}