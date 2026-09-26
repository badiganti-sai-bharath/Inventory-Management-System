using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.Models
{
    public class Department
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public int OrganisationId { get; set; }

        public Organisation? Organisation { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public ICollection<User> Users { get; set; }
            = new List<User>();

        public ICollection<Asset> Assets { get; set; }
            = new List<Asset>();
    }
}