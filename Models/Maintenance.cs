using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models
{
    public class Maintenance
    {
        public int Id { get; set; }

        [Required]
        public int AssetId { get; set; }

        public Asset? Asset { get; set; }

        [Required]
        [StringLength(100)]
        public string MaintenanceType { get; set; } = "Preventive";

        [Required]
        public DateTime ScheduledDate { get; set; }
            = DateTime.Now;

        public DateTime? StartDate { get; set; }

        public DateTime? CompletionDate { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = "Scheduled";

        [StringLength(150)]
        public string? Technician { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(500)]
        public string? Remarks { get; set; }

        public decimal? Cost { get; set; }

        public DateTime CreatedDate { get; set; }
            = DateTime.Now;

        public DateTime? UpdatedDate { get; set; }
    }
}