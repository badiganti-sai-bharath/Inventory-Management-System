using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models
{
    public class User
    {
        public int Id { get; set; }


        // =========================================
        // EMPLOYEE INFORMATION
        // =========================================

        [Required]
        public string EmployeeId { get; set; } = string.Empty;


        [Required]
        public string FirstName { get; set; } = string.Empty;


        [Required]
        public string LastName { get; set; } = string.Empty;


        // =========================================
        // LOGIN INFORMATION
        // =========================================

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;


        [Required]
        public string Username { get; set; } = string.Empty;


        [Required]
        public string PasswordHash { get; set; } = string.Empty;


        // =========================================
        // CONTACT / ORGANISATION
        // =========================================

        public string? MobileNumber { get; set; }

        public string Department { get; set; } = string.Empty;


        // =========================================
        // EXISTING ROLE SYSTEM
        // =========================================

        public int RoleId { get; set; }

        public Role? Role { get; set; }


        // =========================================
        // ACCOUNT STATUS
        // =========================================

        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public DateTime? UpdatedDate { get; set; }


        // =========================================
        // ACCOUNT TYPE MAPPING
        // =========================================

        // If this user is an Asset Manager,
        // this property contains the mapping record.

        public AssetManager? AssetManager { get; set; }


        // If this user is an Inventory Executive,
        // this property contains the mapping record.

        public InventoryManager? InventoryManager { get; set; }


        // =========================================
        // ASSET ASSIGNMENTS
        // =========================================

        public ICollection<AssetAssignment> AssetAssignments { get; set; }
            = new List<AssetAssignment>();


        // =========================================
        // ASSET TRANSFERS
        // =========================================

        public ICollection<AssetTransfer> TransfersFrom { get; set; }
            = new List<AssetTransfer>();


        public ICollection<AssetTransfer> TransfersTo { get; set; }
            = new List<AssetTransfer>();


        public ICollection<AssetTransfer> TransfersPerformed { get; set; }
            = new List<AssetTransfer>();


        // =========================================
        // NOTIFICATIONS
        // =========================================

        public ICollection<Notification> Notifications { get; set; }
            = new List<Notification>();


        // =========================================
        // AUDIT LOGS
        // =========================================

        public ICollection<AuditLog> AuditLogs { get; set; }
            = new List<AuditLog>();
    }
}