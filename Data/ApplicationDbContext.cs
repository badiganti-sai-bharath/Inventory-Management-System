using InventoryManagementSystem.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagementSystem.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }


        // =========================================================
        // DBSETS
        // =========================================================

        public DbSet<User> Users { get; set; }

        public DbSet<AssetManager> AssetManagers { get; set; }

        public DbSet<InventoryManager> InventoryManagers { get; set; }

        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }

        public DbSet<Role> Roles { get; set; }

        // Both names are supported because your existing
        // controllers use _context.Organisation while
        // Program.cs uses _context.Organisations.

        public DbSet<Organisation> Organisation { get; set; }

        public DbSet<Organisation> Organisations { get; set; }

        public DbSet<Department> Departments { get; set; }

        public DbSet<Category> Categories { get; set; }

        public DbSet<Asset> Assets { get; set; }

        public DbSet<AssetAssignment> AssetAssignments { get; set; }

        public DbSet<AssetTransfer> AssetTransfers { get; set; }

        public DbSet<Maintenance> MaintenanceRecords { get; set; }

        public DbSet<Notification> Notifications { get; set; }

        public DbSet<AuditLog> AuditLogs { get; set; }

        public DbSet<Permission> Permissions { get; set; }

        public DbSet<RolePermission> RolePermissions { get; set; }

        // =========================================================
        // MODEL CONFIGURATION
        // =========================================================

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // =====================================================
            // TABLE NAMES
            // =====================================================

            modelBuilder.Entity<User>()
                .ToTable("Users");

            modelBuilder.Entity<AssetManager>()
                .ToTable("AssetManagers");

            modelBuilder.Entity<InventoryManager>()
                .ToTable("InventoryManagers");

            modelBuilder.Entity<PasswordResetToken>()
                .ToTable("PasswordResetTokens");

            modelBuilder.Entity<Role>()
                .ToTable("Roles");

            // Your existing database/runtime is using
            // the singular Organisation table.

            modelBuilder.Entity<Organisation>()
                .ToTable("Organisation");

            modelBuilder.Entity<Department>()
                .ToTable("Departments");

            modelBuilder.Entity<Category>()
                .ToTable("Categories");

            modelBuilder.Entity<Asset>()
                .ToTable("Assets");

            modelBuilder.Entity<AssetAssignment>()
                .ToTable("AssetAssignments");

            modelBuilder.Entity<AssetTransfer>()
                .ToTable("AssetTransfers");

            modelBuilder.Entity<Maintenance>()
                .ToTable("MaintenanceRecords");

            modelBuilder.Entity<Notification>()
                .ToTable("Notifications");

            modelBuilder.Entity<AuditLog>()
                .ToTable("AuditLogs");

            modelBuilder.Entity<Permission>()
                .ToTable("Permissions");

            modelBuilder.Entity<RolePermission>()
                .ToTable("RolePermissions");

            // =====================================================
            // USER
            // =====================================================

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();

            modelBuilder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================================
            // USER - ASSET MANAGER
            // =====================================================

            modelBuilder.Entity<AssetManager>()
                .HasIndex(am => am.UserId)
                .IsUnique();

            modelBuilder.Entity<AssetManager>()
                .HasOne(am => am.User)
                .WithOne(u => u.AssetManager)
                .HasForeignKey<AssetManager>(
                    am => am.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // =====================================================
            // USER - INVENTORY MANAGER
            // =====================================================

            modelBuilder.Entity<InventoryManager>()
                .HasIndex(im => im.UserId)
                .IsUnique();

            modelBuilder.Entity<InventoryManager>()
                .HasOne(im => im.User)
                .WithOne(u => u.InventoryManager)
                .HasForeignKey<InventoryManager>(
                    im => im.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // =====================================================
            // PASSWORD RESET TOKEN - USER
            // =====================================================

            modelBuilder.Entity<PasswordResetToken>()
                .HasIndex(t => t.UserId);

            modelBuilder.Entity<PasswordResetToken>()
                .HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // =====================================================
            // DEPARTMENT
            // =====================================================

            modelBuilder.Entity<Department>()
                .HasOne(d => d.Organisation)
                .WithMany(o => o.Departments)
                .HasForeignKey(d => d.OrganisationId)
                .OnDelete(DeleteBehavior.Cascade);

            // =====================================================
            // ASSET - ORGANISATION
            // =====================================================

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.Organisation)
                .WithMany(o => o.Assets)
                .HasForeignKey(a => a.OrganisationId)
                .OnDelete(DeleteBehavior.SetNull);

            // =====================================================
            // ASSET - DEPARTMENT
            // =====================================================

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.Department)
                .WithMany(d => d.Assets)
                .HasForeignKey(a => a.DepartmentId)
                .OnDelete(DeleteBehavior.SetNull);

            // =====================================================
            // ASSET - CATEGORY
            // =====================================================

            modelBuilder.Entity<Asset>()
                .HasOne(a => a.Category)
                .WithMany(c => c.Assets)
                .HasForeignKey(a => a.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Asset>()
                .HasIndex(a => a.AssetCode)
                .IsUnique();

            // =====================================================
            // ASSET ASSIGNMENT - ASSET
            // =====================================================

            modelBuilder.Entity<AssetAssignment>()
                .HasOne(a => a.Asset)
                .WithMany(a => a.Assignments)
                .HasForeignKey(a => a.AssetId)
                .OnDelete(DeleteBehavior.Cascade);

            // =====================================================
            // ASSET ASSIGNMENT - USER
            // =====================================================

            modelBuilder.Entity<AssetAssignment>()
                .HasOne(a => a.User)
                .WithMany(u => u.AssetAssignments)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================================
            // ASSET TRANSFER - ASSET
            // =====================================================

            modelBuilder.Entity<AssetTransfer>()
                .HasOne(t => t.Asset)
                .WithMany(a => a.Transfers)
                .HasForeignKey(t => t.AssetId)
                .OnDelete(DeleteBehavior.Cascade);

            // =====================================================
            // ASSET TRANSFER - FROM USER
            // =====================================================

            modelBuilder.Entity<AssetTransfer>()
                .HasOne(t => t.FromUser)
                .WithMany(u => u.TransfersFrom)
                .HasForeignKey(t => t.FromUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================================
            // ASSET TRANSFER - TO USER
            // =====================================================

            modelBuilder.Entity<AssetTransfer>()
                .HasOne(t => t.ToUser)
                .WithMany(u => u.TransfersTo)
                .HasForeignKey(t => t.ToUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================================
            // ASSET TRANSFER - TRANSFERRED BY USER
            // =====================================================

            modelBuilder.Entity<AssetTransfer>()
                .HasOne(t => t.TransferredByUser)
                .WithMany(u => u.TransfersPerformed)
                .HasForeignKey(t => t.TransferredByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // =====================================================
            // MAINTENANCE
            // =====================================================

            modelBuilder.Entity<Maintenance>()
                .HasOne(m => m.Asset)
                .WithMany(a => a.MaintenanceRecords)
                .HasForeignKey(m => m.AssetId)
                .OnDelete(DeleteBehavior.Cascade);

            // =====================================================
            // NOTIFICATION
            // =====================================================

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // =====================================================
            // AUDIT LOG
            // =====================================================

            modelBuilder.Entity<AuditLog>()
                .HasOne(a => a.User)
                .WithMany(u => u.AuditLogs)
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            // =====================================================
            // ROLE PERMISSION PRIMARY KEY
            // =====================================================

            modelBuilder.Entity<RolePermission>()
                .HasKey(rp => new
                {
                    rp.RoleId,
                    rp.PermissionId
                });

            // =====================================================
            // ROLE PERMISSION - ROLE
            // =====================================================

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Role)
                .WithMany(r => r.RolePermissions)
                .HasForeignKey(rp => rp.RoleId)
                .OnDelete(DeleteBehavior.Cascade);

            // =====================================================
            // ROLE PERMISSION - PERMISSION
            // =====================================================

            modelBuilder.Entity<RolePermission>()
                .HasOne(rp => rp.Permission)
                .WithMany(p => p.RolePermissions)
                .HasForeignKey(rp => rp.PermissionId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
