using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models
{
    public class Organisation
    {
        public int Id { get; set; }

        // ============================================================
        // BASIC INFORMATION
        // ============================================================

        [Required(ErrorMessage = "Organisation name is required.")]
        [StringLength(150)]
        [Display(Name = "Organisation Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(50)]
        [Display(Name = "Organisation Code")]
        public string? Code { get; set; }


        // ============================================================
        // ADDRESS
        // ============================================================

        [StringLength(250)]
        public string? Address { get; set; }

        [StringLength(100)]
        public string? City { get; set; }

        [StringLength(100)]
        public string? State { get; set; }

        [StringLength(100)]
        public string? Country { get; set; }

        [StringLength(20)]
        [Display(Name = "Postal Code")]
        public string? PostalCode { get; set; }


        // ============================================================
        // CONTACT INFORMATION
        // ============================================================

        [StringLength(100)]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [Display(Name = "Contact Email")]
        public string? ContactEmail { get; set; }

        [StringLength(20)]
        [Display(Name = "Contact Number")]
        public string? ContactNumber { get; set; }

        [StringLength(250)]
        [Url(ErrorMessage = "Enter a valid website URL.")]
        public string? Website { get; set; }


        // ============================================================
        // STATUS
        // ============================================================

        public bool IsActive { get; set; } = true;


        // ============================================================
        // AUDIT
        // ============================================================

        public DateTime CreatedDate { get; set; } = DateTime.Now;


        // ============================================================
        // RELATIONSHIPS
        // ============================================================

        public ICollection<Department> Departments { get; set; }
            = new List<Department>();

        public ICollection<Asset> Assets { get; set; }
            = new List<Asset>();
    }
}