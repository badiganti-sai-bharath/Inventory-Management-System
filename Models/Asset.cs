using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models
{
    public class Asset
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string AssetCode { get; set; } = string.Empty;

        [Required]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [StringLength(100)]
        public string? SerialNumber { get; set; }

        public int CategoryId { get; set; }

        public Category? Category { get; set; }

        public int? OrganisationId { get; set; }

        public Organisation? Organisation { get; set; }

        public int? DepartmentId { get; set; }

        public Department? Department { get; set; }

        [StringLength(150)]
        public string? Vendor { get; set; }

        public DateTime? PurchaseDate { get; set; }

        public decimal? PurchaseCost { get; set; }

        [StringLength(250)]
        public string? Location { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        public string Status { get; set; } = "Available";

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public DateTime? UpdatedDate { get; set; }

        public ICollection<AssetAssignment> Assignments { get; set; }
            = new List<AssetAssignment>();

        public ICollection<AssetTransfer> Transfers { get; set; }
            = new List<AssetTransfer>();

        public ICollection<Maintenance> MaintenanceRecords { get; set; }
            = new List<Maintenance>();
    }
}