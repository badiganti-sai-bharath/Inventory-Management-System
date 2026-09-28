using System;
using InventoryManagementSystem.Authorization;
using InventoryManagementSystem.Data;
using InventoryManagementSystem.Data.Services;
using InventoryManagementSystem.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

// ============================================================
// BUILDER
// ============================================================

var builder = WebApplication.CreateBuilder(args);


// ============================================================
// MVC
// ============================================================

builder.Services.AddControllersWithViews();


// ============================================================
// DATABASE
// ============================================================

var databasePath = Path.Combine(
    builder.Environment.ContentRootPath,
    "assetnexus.db"
);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite($"Data Source={databasePath}"));


// ============================================================
// EMAIL CONFIGURATION
// ============================================================

builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));


// ============================================================
// APPLICATION SERVICES
// ============================================================

builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<PasswordService>();


// ============================================================
// AUTHENTICATION
// ============================================================

builder.Services
    .AddAuthentication("InventoryCookie")
    .AddCookie("InventoryCookie", options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";

        options.ExpireTimeSpan =
            TimeSpan.FromHours(8);

        options.SlidingExpiration = true;

        options.Cookie.Name =
            "AssetNexusAuth";

        options.Cookie.HttpOnly = true;

        options.Cookie.IsEssential = true;
    });


// ============================================================
// AUTHORIZATION
// ============================================================

builder.Services.AddAuthorization();


// ============================================================
// CUSTOM PERMISSION POLICY PROVIDER
// ============================================================

builder.Services.AddSingleton<
    IAuthorizationPolicyProvider,
    PermissionPolicyProvider>();


// ============================================================
// CUSTOM PERMISSION HANDLER
// ============================================================

builder.Services.AddSingleton<
    IAuthorizationHandler,
    PermissionHandler>();


var app = builder.Build();


// ============================================================
// DATABASE INITIALIZATION
// ============================================================

using (var scope = app.Services.CreateScope())
{
    var context =
        scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();


    // --------------------------------------------------------
    // CREATE DATABASE/TABLES IF THEY DO NOT EXIST
    // --------------------------------------------------------

    context.Database.EnsureCreated();


    // --------------------------------------------------------
    // ORGANISATION TABLE
    // --------------------------------------------------------

    EnsureOrganisationTableExists(context);


    // --------------------------------------------------------
    // REPAIR EXISTING DATABASE
    // --------------------------------------------------------

    RepairDatabaseSchema(context);


    // --------------------------------------------------------
    // AUDIT LOG TABLE
    // --------------------------------------------------------

    EnsureAuditLogTableExists(context);


    // --------------------------------------------------------
    // NOTIFICATION TABLE
    // --------------------------------------------------------

    EnsureNotificationTableExists(context);


    // --------------------------------------------------------
    // ACCOUNT MAPPING TABLES
    // --------------------------------------------------------

    EnsureAssetManagerTableExists(context);
    EnsureInventoryManagerTableExists(context);
    EnsurePasswordResetTokenTableExists(context);


    // --------------------------------------------------------
    // SEED ROLES
    // --------------------------------------------------------

    SeedRoles(context);


    // --------------------------------------------------------
    // SEED PERMISSIONS
    // --------------------------------------------------------

    SeedPermissions(context);


    // --------------------------------------------------------
    // SEED ROLE PERMISSIONS
    // --------------------------------------------------------

    SeedRolePermissions(context);


    // --------------------------------------------------------
    // SEED INITIAL DATA
    // --------------------------------------------------------

    SeedInitialData(context);


    // --------------------------------------------------------
    // SEED ACCOUNT MAPPINGS
    // --------------------------------------------------------

    var passwordService =
        scope.ServiceProvider
            .GetRequiredService<PasswordService>();

    SeedAccountMappings(context, passwordService);
}


// ============================================================
// ERROR HANDLING
// ============================================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}


// ============================================================
// HTTPS
// ============================================================

app.UseHttpsRedirection();


// ============================================================
// STATIC FILES
// ============================================================

app.UseStaticFiles();


// ============================================================
// ROUTING
// ============================================================

app.UseRouting();


// ============================================================
// AUTHENTICATION
// ============================================================

app.UseAuthentication();


// ============================================================
// AUTHORIZATION
// ============================================================

app.UseAuthorization();


// ============================================================
// DEFAULT ROUTE
// ============================================================

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");


// ============================================================
// RUN
// ============================================================

app.Run();


// ====================================================================
// DATABASE SCHEMA REPAIR
// ====================================================================

static void RepairDatabaseSchema(
    ApplicationDbContext context)
{
    var connection =
        context.Database.GetDbConnection();

    bool shouldClose =
        connection.State !=
        System.Data.ConnectionState.Open;

    if (shouldClose)
    {
        connection.Open();
    }

    try
    {
        // ------------------------------------------------------------
        // MaintenanceRecords
        // ------------------------------------------------------------

        EnsureColumn(
            connection,
            "MaintenanceRecords",
            "AssetId",
            "INTEGER NOT NULL DEFAULT 0");

        EnsureColumn(
            connection,
            "MaintenanceRecords",
            "MaintenanceType",
            "TEXT NOT NULL DEFAULT 'Preventive'");

        EnsureColumn(
            connection,
            "MaintenanceRecords",
            "ScheduledDate",
            "TEXT NOT NULL DEFAULT '2000-01-01 00:00:00'");

        EnsureColumn(
            connection,
            "MaintenanceRecords",
            "StartDate",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "MaintenanceRecords",
            "CompletionDate",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "MaintenanceRecords",
            "Status",
            "TEXT NOT NULL DEFAULT 'Scheduled'");

        EnsureColumn(
            connection,
            "MaintenanceRecords",
            "Technician",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "MaintenanceRecords",
            "Description",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "MaintenanceRecords",
            "Remarks",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "MaintenanceRecords",
            "Cost",
            "NUMERIC NULL");

        EnsureColumn(
            connection,
            "MaintenanceRecords",
            "CreatedDate",
            "TEXT NOT NULL DEFAULT '2000-01-01 00:00:00'");

        EnsureColumn(
            connection,
            "MaintenanceRecords",
            "UpdatedDate",
            "TEXT NULL");


        // ------------------------------------------------------------
        // AssetAssignments
        // ------------------------------------------------------------

        EnsureColumn(
            connection,
            "AssetAssignments",
            "Remarks",
            "TEXT NULL");


        // ------------------------------------------------------------
        // AssetTransfers
        // ------------------------------------------------------------

        EnsureColumn(
            connection,
            "AssetTransfers",
            "Remarks",
            "TEXT NULL");


        // ------------------------------------------------------------
        // Organisation
        // ------------------------------------------------------------

        EnsureColumn(
            connection,
            "Organisation",
            "Code",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "City",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "State",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "Country",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "PostalCode",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "Website",
            "TEXT NULL");
    }
    finally
    {
        if (shouldClose)
        {
            connection.Close();
        }
    }
}


// ====================================================================
// ENSURE COLUMN EXISTS
// ====================================================================

static void EnsureColumn(
    System.Data.Common.DbConnection connection,
    string tableName,
    string columnName,
    string columnDefinition)
{
    // If the table itself does not exist, do nothing.
    // The corresponding table creation method will handle it.
    if (!TableExists(connection, tableName))
    {
        return;
    }

    using var command =
        connection.CreateCommand();

    command.CommandText =
        $"PRAGMA table_info(\"{tableName}\");";

    using var reader =
        command.ExecuteReader();

    bool exists = false;

    while (reader.Read())
    {
        string existingColumn =
            reader["name"]?.ToString() ?? "";

        if (existingColumn.Equals(
            columnName,
            StringComparison.OrdinalIgnoreCase))
        {
            exists = true;
            break;
        }
    }

    reader.Close();


    if (!exists)
    {
        using var alterCommand =
            connection.CreateCommand();

        alterCommand.CommandText =
            $"ALTER TABLE \"{tableName}\" " +
            $"ADD COLUMN \"{columnName}\" " +
            $"{columnDefinition};";

        alterCommand.ExecuteNonQuery();
    }
}


// ====================================================================
// ORGANISATION TABLE
// ====================================================================

static void EnsureOrganisationTableExists(
    ApplicationDbContext context)
{
    var connection =
        context.Database.GetDbConnection();

    bool shouldClose =
        connection.State !=
        System.Data.ConnectionState.Open;

    if (shouldClose)
    {
        connection.Open();
    }

    try
    {
        bool singularExists =
            TableExists(
                connection,
                "Organisation");

        bool pluralExists =
            TableExists(
                connection,
                "Organisations");


        // ------------------------------------------------------------
        // Rename old plural table
        // ------------------------------------------------------------

        if (!singularExists && pluralExists)
        {
            using var renameCommand =
                connection.CreateCommand();

            renameCommand.CommandText =
                """
                ALTER TABLE "Organisations"
                RENAME TO "Organisation";
                """;

            renameCommand.ExecuteNonQuery();

            singularExists = true;
        }


        // ------------------------------------------------------------
        // Create table if missing
        // ------------------------------------------------------------

        if (!singularExists)
        {
            using var createCommand =
                connection.CreateCommand();

            createCommand.CommandText =
                """
                CREATE TABLE IF NOT EXISTS "Organisation" (

                    "Id" INTEGER NOT NULL
                        CONSTRAINT "PK_Organisation"
                        PRIMARY KEY AUTOINCREMENT,

                    "Name" TEXT NOT NULL,

                    "Code" TEXT NULL,

                    "Address" TEXT NULL,

                    "City" TEXT NULL,

                    "State" TEXT NULL,

                    "Country" TEXT NULL,

                    "PostalCode" TEXT NULL,

                    "ContactEmail" TEXT NULL,

                    "ContactNumber" TEXT NULL,

                    "Website" TEXT NULL,

                    "IsActive" INTEGER NOT NULL
                        DEFAULT 1,

                    "CreatedDate" TEXT NOT NULL
                        DEFAULT CURRENT_TIMESTAMP
                );
                """;

            createCommand.ExecuteNonQuery();
        }


        // ------------------------------------------------------------
        // Repair Organisation table
        // ------------------------------------------------------------

        EnsureColumn(
            connection,
            "Organisation",
            "Name",
            "TEXT NOT NULL DEFAULT ''");

        EnsureColumn(
            connection,
            "Organisation",
            "Code",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "Address",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "City",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "State",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "Country",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "PostalCode",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "ContactEmail",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "ContactNumber",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "Website",
            "TEXT NULL");

        EnsureColumn(
            connection,
            "Organisation",
            "IsActive",
            "INTEGER NOT NULL DEFAULT 1");

        EnsureColumn(
            connection,
            "Organisation",
            "CreatedDate",
            "TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP");
    }
    finally
    {
        if (shouldClose)
        {
            connection.Close();
        }
    }
}


// ====================================================================
// AUDIT LOG TABLE
// ====================================================================

static void EnsureAuditLogTableExists(
    ApplicationDbContext context)
{
    var connection =
        context.Database.GetDbConnection();

    bool shouldClose =
        connection.State !=
        System.Data.ConnectionState.Open;

    if (shouldClose)
    {
        connection.Open();
    }

    try
    {
        // ------------------------------------------------------------
        // Create AuditLogs table if it does not exist
        // ------------------------------------------------------------

        using (var createCommand =
               connection.CreateCommand())
        {
            createCommand.CommandText =
                """
                CREATE TABLE IF NOT EXISTS "AuditLogs" (

                    "Id" INTEGER NOT NULL
                        CONSTRAINT "PK_AuditLogs"
                        PRIMARY KEY AUTOINCREMENT,

                    "Action" TEXT NOT NULL,

                    "EntityName" TEXT NOT NULL,

                    "EntityId" INTEGER NULL,

                    "UserId" INTEGER NULL,

                    "Description" TEXT NOT NULL,

                    "CreatedDate" TEXT NOT NULL
                        DEFAULT CURRENT_TIMESTAMP
                );
                """;

            createCommand.ExecuteNonQuery();
        }


        // ------------------------------------------------------------
        // Repair existing AuditLogs table
        // ------------------------------------------------------------

        EnsureColumn(
            connection,
            "AuditLogs",
            "Action",
            "TEXT NOT NULL DEFAULT 'Unknown'");

        EnsureColumn(
            connection,
            "AuditLogs",
            "EntityName",
            "TEXT NOT NULL DEFAULT 'Unknown'");

        EnsureColumn(
            connection,
            "AuditLogs",
            "EntityId",
            "INTEGER NULL");

        EnsureColumn(
            connection,
            "AuditLogs",
            "UserId",
            "INTEGER NULL");

        EnsureColumn(
            connection,
            "AuditLogs",
            "Description",
            "TEXT NOT NULL DEFAULT ''");

        EnsureColumn(
            connection,
            "AuditLogs",
            "CreatedDate",
            "TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP");
    }
    finally
    {
        if (shouldClose)
        {
            connection.Close();
        }
    }
}


// ====================================================================
// NOTIFICATION TABLE
// ====================================================================

static void EnsureNotificationTableExists(
    ApplicationDbContext context)
{
    var connection =
        context.Database.GetDbConnection();

    bool shouldClose =
        connection.State !=
        System.Data.ConnectionState.Open;

    if (shouldClose)
    {
        connection.Open();
    }

    try
    {
        // ------------------------------------------------------------
        // Create table if missing
        // ------------------------------------------------------------

        using (var createCommand =
               connection.CreateCommand())
        {
            createCommand.CommandText =
                """
                CREATE TABLE IF NOT EXISTS "Notifications" (

                    "Id" INTEGER NOT NULL
                        CONSTRAINT "PK_Notifications"
                        PRIMARY KEY AUTOINCREMENT,

                    "UserId" INTEGER NOT NULL,

                    "Message" TEXT NOT NULL,

                    "NotificationType" TEXT NOT NULL,

                    "EntityId" INTEGER NULL,

                    "IsRead" INTEGER NOT NULL
                        DEFAULT 0,

                    "CreatedDate" TEXT NOT NULL
                        DEFAULT CURRENT_TIMESTAMP
                );
                """;

            createCommand.ExecuteNonQuery();
        }


        // ------------------------------------------------------------
        // Repair existing Notifications table
        // ------------------------------------------------------------

        EnsureColumn(
            connection,
            "Notifications",
            "UserId",
            "INTEGER NOT NULL DEFAULT 0");

        EnsureColumn(
            connection,
            "Notifications",
            "Message",
            "TEXT NOT NULL DEFAULT ''");

        EnsureColumn(
            connection,
            "Notifications",
            "NotificationType",
            "TEXT NOT NULL DEFAULT 'Information'");

        EnsureColumn(
            connection,
            "Notifications",
            "EntityId",
            "INTEGER NULL");

        EnsureColumn(
            connection,
            "Notifications",
            "IsRead",
            "INTEGER NOT NULL DEFAULT 0");

        EnsureColumn(
            connection,
            "Notifications",
            "CreatedDate",
            "TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP");
    }
    finally
    {
        if (shouldClose)
        {
            connection.Close();
        }
    }
}


// ====================================================================
// CHECK TABLE EXISTS
// ====================================================================

static bool TableExists(
    System.Data.Common.DbConnection connection,
    string tableName)
{
    using var command =
        connection.CreateCommand();

    command.CommandText =
        """
        SELECT COUNT(*)
        FROM sqlite_master
        WHERE type = 'table'
        AND name = $tableName;
        """;


    var parameter =
        command.CreateParameter();

    parameter.ParameterName =
        "$tableName";

    parameter.Value =
        tableName;

    command.Parameters.Add(parameter);


    long count =
        Convert.ToInt64(
            command.ExecuteScalar());


    return count > 0;
}


// ====================================================================
// ASSET MANAGER TABLE
// ====================================================================

static void EnsureAssetManagerTableExists(
    ApplicationDbContext context)
{
    var connection =
        context.Database.GetDbConnection();

    bool shouldClose =
        connection.State !=
        System.Data.ConnectionState.Open;

    if (shouldClose)
    {
        connection.Open();
    }

    try
    {
        using var command = connection.CreateCommand();

        command.CommandText =
            """
            CREATE TABLE IF NOT EXISTS "AssetManagers" (
                "Id" INTEGER NOT NULL
                    CONSTRAINT "PK_AssetManagers"
                    PRIMARY KEY AUTOINCREMENT,
                "UserId" INTEGER NOT NULL,
                "IsActive" INTEGER NOT NULL DEFAULT 1,
                "CreatedDate" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                CONSTRAINT "FK_AssetManagers_Users_UserId"
                    FOREIGN KEY ("UserId") REFERENCES "Users" ("Id")
                    ON DELETE CASCADE
            );

            CREATE UNIQUE INDEX IF NOT EXISTS "IX_AssetManagers_UserId"
                ON "AssetManagers" ("UserId");
            """;

        command.ExecuteNonQuery();
    }
    finally
    {
        if (shouldClose)
        {
            connection.Close();
        }
    }
}


// ====================================================================
// INVENTORY MANAGER TABLE
// ====================================================================

static void EnsureInventoryManagerTableExists(
    ApplicationDbContext context)
{
    var connection =
        context.Database.GetDbConnection();

    bool shouldClose =
        connection.State !=
        System.Data.ConnectionState.Open;

    if (shouldClose)
    {
        connection.Open();
    }

    try
    {
        using var command = connection.CreateCommand();

        command.CommandText =
            """
            CREATE TABLE IF NOT EXISTS "InventoryManagers" (
                "Id" INTEGER NOT NULL
                    CONSTRAINT "PK_InventoryManagers"
                    PRIMARY KEY AUTOINCREMENT,
                "UserId" INTEGER NOT NULL,
                "IsActive" INTEGER NOT NULL DEFAULT 1,
                "CreatedDate" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
                CONSTRAINT "FK_InventoryManagers_Users_UserId"
                    FOREIGN KEY ("UserId") REFERENCES "Users" ("Id")
                    ON DELETE CASCADE
            );

            CREATE UNIQUE INDEX IF NOT EXISTS "IX_InventoryManagers_UserId"
                ON "InventoryManagers" ("UserId");
            """;

        command.ExecuteNonQuery();
    }
    finally
    {
        if (shouldClose)
        {
            connection.Close();
        }
    }
}


// ====================================================================
// PASSWORD RESET TOKEN TABLE
// ====================================================================

static void EnsurePasswordResetTokenTableExists(
    ApplicationDbContext context)
{
    var connection =
        context.Database.GetDbConnection();

    bool shouldClose =
        connection.State !=
        System.Data.ConnectionState.Open;

    if (shouldClose)
    {
        connection.Open();
    }

    try
    {
        using var command =
            connection.CreateCommand();

        command.CommandText =
            """
            CREATE TABLE IF NOT EXISTS "PasswordResetTokens" (

                "Id" INTEGER NOT NULL
                    CONSTRAINT "PK_PasswordResetTokens"
                    PRIMARY KEY AUTOINCREMENT,

                "UserId" INTEGER NOT NULL,

                "CodeHash" TEXT NOT NULL,

                "ExpiresAt" TEXT NOT NULL,

                "CreatedDate" TEXT NOT NULL
                    DEFAULT CURRENT_TIMESTAMP,

                "IsUsed" INTEGER NOT NULL
                    DEFAULT 0,

                CONSTRAINT "FK_PasswordResetTokens_Users_UserId"
                    FOREIGN KEY ("UserId")
                    REFERENCES "Users" ("Id")
                    ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS
                "IX_PasswordResetTokens_UserId"
                ON "PasswordResetTokens" ("UserId");
            """;

        command.ExecuteNonQuery();
    }
    finally
    {
        if (shouldClose)
        {
            connection.Close();
        }
    }
}


// ====================================================================
// SEED ACCOUNT MAPPINGS
// ====================================================================

static void SeedAccountMappings(
    ApplicationDbContext context,
    PasswordService passwordService)
{
    var assetManagerRole =
        context.Roles.FirstOrDefault(
            r => r.Name == "Asset Manager");

    var inventoryExecutiveRole =
        context.Roles.FirstOrDefault(
            r => r.Name == "Inventory Executive");

    if (assetManagerRole == null ||
        inventoryExecutiveRole == null)
    {
        return;
    }


    // ------------------------------------------------------------
    // ASSET MANAGER LOGIN ACCOUNT
    // ------------------------------------------------------------

    var assetManagerUser =
        context.Users.FirstOrDefault(
            u => u.Email.ToLower() ==
                 "admin@assetnexus.com");

    if (assetManagerUser == null)
    {
        assetManagerUser = new User
        {
            EmployeeId = "EMP-ADMIN-001",
            FirstName = "Asset",
            LastName = "Manager",
            Email = "admin@assetnexus.com",
            Username = "assetmanager",
            PasswordHash =
                passwordService.HashPassword("Admin@123"),
            MobileNumber = "0000000000",
            Department = "Administration",
            RoleId = assetManagerRole.Id,
            IsActive = true,
            CreatedDate = DateTime.Now
        };

        context.Users.Add(assetManagerUser);
        context.SaveChanges();
    }
    else
    {
        // Repair the known demo Asset Manager account so that
        // login works even when the account already existed.
        assetManagerUser.RoleId = assetManagerRole.Id;
        assetManagerUser.Username = "assetmanager";
        assetManagerUser.Email = "admin@assetnexus.com";
        assetManagerUser.IsActive = true;
        assetManagerUser.PasswordHash =
            passwordService.HashPassword("Admin@123");
        assetManagerUser.UpdatedDate = DateTime.Now;

        context.SaveChanges();
    }

    var assetManagerMapping =
        context.AssetManagers.FirstOrDefault(
            am => am.UserId == assetManagerUser.Id);

    if (assetManagerMapping == null)
    {
        context.AssetManagers.Add(
            new AssetManager
            {
                UserId = assetManagerUser.Id,
                IsActive = true,
                CreatedDate = DateTime.Now
            });
    }
    else
    {
        assetManagerMapping.IsActive = true;
    }

    context.SaveChanges();


    // ------------------------------------------------------------
    // INVENTORY EXECUTIVE MAPPINGS
    // ------------------------------------------------------------

    var inventoryExecutives =
        context.Users
            .Where(u =>
                u.RoleId == inventoryExecutiveRole.Id)
            .ToList();

    foreach (var user in inventoryExecutives)
    {
        var mapping =
            context.InventoryManagers.FirstOrDefault(
                im => im.UserId == user.Id);

        if (mapping == null)
        {
            context.InventoryManagers.Add(
                new InventoryManager
                {
                    UserId = user.Id,
                    IsActive = user.IsActive,
                    CreatedDate = DateTime.Now
                });
        }
        else
        {
            mapping.IsActive = user.IsActive;
        }
    }

    context.SaveChanges();
}


// ====================================================================
// SEED ROLES
// ====================================================================

static void SeedRoles(
    ApplicationDbContext context)
{
    string[] roles =
    {
        "Asset Manager",
        "Inventory Executive",
        "User"
    };


    foreach (string roleName in roles)
    {
        bool exists =
            context.Roles.Any(
                r => r.Name == roleName);


        if (!exists)
        {
            context.Roles.Add(
                new Role
                {
                    Name = roleName
                });
        }
    }


    context.SaveChanges();
}


// ====================================================================
// SEED PERMISSIONS
// ====================================================================

static void SeedPermissions(
    ApplicationDbContext context)
{
    var permissions =
        new Dictionary<string, string>
        {
            ["Dashboard.View"] =
                "View dashboard",

            ["Asset.View"] =
                "View assets",

            ["Asset.Create"] =
                "Create assets",

            ["Asset.Edit"] =
                "Edit assets",

            ["Asset.Delete"] =
                "Delete assets",

            ["Category.View"] =
                "View categories",

            ["Category.Create"] =
                "Create categories",

            ["Category.Edit"] =
                "Edit categories",

            ["Category.Delete"] =
                "Delete categories",

            ["Assignment.View"] =
                "View asset assignments",

            ["Assignment.Create"] =
                "Create asset assignments",

            ["Assignment.Edit"] =
                "Edit asset assignments",

            ["Assignment.Return"] =
                "Return assigned assets",

            ["Transfer.View"] =
                "View asset transfers",

            ["Transfer.Create"] =
                "Create asset transfers",

            ["Transfer.Delete"] =
                "Delete asset transfers",

            ["Maintenance.View"] =
                "View maintenance records",

            ["Maintenance.Create"] =
                "Create maintenance records",

            ["Maintenance.Edit"] =
                "Edit maintenance records",

            ["Maintenance.Delete"] =
                "Delete maintenance records",

            ["Organisation.View"] =
                "View organisation",

            ["Organisation.Create"] =
                "Create organisation",

            ["Organisation.Edit"] =
                "Edit organisation",

            ["Organisation.Delete"] =
                "Delete organisation",

            ["Department.View"] =
                "View departments",

            ["Department.Create"] =
                "Create departments",

            ["Department.Edit"] =
                "Edit departments",

            ["Department.Delete"] =
                "Delete departments",

            ["User.View"] =
                "View users",

            ["User.Create"] =
                "Create users",

            ["User.Edit"] =
                "Edit users",

            ["User.Delete"] =
                "Delete users",

            ["Permission.View"] =
                "View permissions",

            ["Permission.Create"] =
                "Create permissions",

            ["Permission.Edit"] =
                "Edit permissions",

            ["Permission.Delete"] =
                "Delete permissions",

            ["Report.View"] =
                "View reports"
        };


    foreach (var item in permissions)
    {
        bool exists =
            context.Permissions.Any(
                p => p.Name == item.Key);


        if (!exists)
        {
            context.Permissions.Add(
                new Permission
                {
                    Name = item.Key,
                    Description = item.Value
                });
        }
    }


    context.SaveChanges();
}


// ====================================================================
// SEED ROLE PERMISSIONS
// ====================================================================

static void SeedRolePermissions(
    ApplicationDbContext context)
{
    var assetManager =
        context.Roles.FirstOrDefault(
            r => r.Name == "Asset Manager");

    var inventoryExecutive =
        context.Roles.FirstOrDefault(
            r => r.Name == "Inventory Executive");

    var userRole =
        context.Roles.FirstOrDefault(
            r => r.Name == "User");


    if (assetManager == null ||
        inventoryExecutive == null ||
        userRole == null)
    {
        return;
    }


    // ------------------------------------------------------------
    // ASSET MANAGER
    // ------------------------------------------------------------

    var allPermissions =
        context.Permissions.ToList();


    foreach (var permission in allPermissions)
    {
        AddRolePermission(
            context,
            assetManager.Id,
            permission.Id);
    }


    // ------------------------------------------------------------
    // INVENTORY EXECUTIVE
    // ------------------------------------------------------------

    string[] inventoryExecutivePermissions =
    {
        "Dashboard.View",

        "Asset.View",
        "Asset.Create",
        "Asset.Edit",

        "Category.View",
        "Category.Create",
        "Category.Edit",

        "Assignment.View",
        "Assignment.Create",
        "Assignment.Edit",
        "Assignment.Return",

        "Transfer.View",
        "Transfer.Create",

        "Maintenance.View",
        "Maintenance.Create",
        "Maintenance.Edit",

        "Report.View"
    };


    foreach (
        string permissionName
        in inventoryExecutivePermissions)
    {
        var permission =
            context.Permissions.FirstOrDefault(
                p => p.Name == permissionName);


        if (permission != null)
        {
            AddRolePermission(
                context,
                inventoryExecutive.Id,
                permission.Id);
        }
    }


    // ------------------------------------------------------------
    // USER
    // ------------------------------------------------------------

    var dashboardPermission =
        context.Permissions.FirstOrDefault(
            p => p.Name == "Dashboard.View");


    if (dashboardPermission != null)
    {
        AddRolePermission(
            context,
            userRole.Id,
            dashboardPermission.Id);
    }


    context.SaveChanges();
}


// ====================================================================
// ADD ROLE PERMISSION
// ====================================================================

static void AddRolePermission(
    ApplicationDbContext context,
    int roleId,
    int permissionId)
{
    bool exists =
        context.RolePermissions.Any(
            rp =>
                rp.RoleId == roleId &&
                rp.PermissionId == permissionId);


    if (!exists)
    {
        context.RolePermissions.Add(
            new RolePermission
            {
                RoleId = roleId,
                PermissionId = permissionId
            });
    }
}


// ====================================================================
// SEED INITIAL DATA
// ====================================================================

static void SeedInitialData(
    ApplicationDbContext context)
{
    // ------------------------------------------------------------
    // ORGANISATION
    // ------------------------------------------------------------

    if (!context.Organisation.Any())
    {
        context.Organisation.Add(
            new Organisation
            {
                Name =
                    "AssetNexus Organisation",

                Code =
                    "ANX001",

                Address =
                    "Organisation Address",

                City =
                    "Vizianagaram",

                State =
                    "Andhra Pradesh",

                Country =
                    "India",

                PostalCode =
                    "535001",

                ContactEmail =
                    "admin@assetnexus.com",

                ContactNumber =
                    "0000000000",

                Website =
                    "https://assetnexus.com",

                IsActive = true,

                CreatedDate =
                    DateTime.Now
            });

        context.SaveChanges();
    }


    // ------------------------------------------------------------
    // CATEGORIES
    // ------------------------------------------------------------

    if (!context.Categories.Any())
    {
        context.Categories.AddRange(

            new Category
            {
                Name = "Laptop"
            },

            new Category
            {
                Name = "Desktop"
            },

            new Category
            {
                Name = "Monitor"
            },

            new Category
            {
                Name = "Printer"
            },

            new Category
            {
                Name = "Networking"
            },

            new Category
            {
                Name = "Mobile"
            },

            new Category
            {
                Name = "Other"
            }
        );

        context.SaveChanges();
    }


    // ------------------------------------------------------------
    // DEPARTMENTS
    // ------------------------------------------------------------

    var organisation =
        context.Organisation.FirstOrDefault();


    if (organisation != null &&
        !context.Departments.Any())
    {
        context.Departments.AddRange(

            new Department
            {
                Name = "IT",

                OrganisationId =
                    organisation.Id
            },

            new Department
            {
                Name = "HR",

                OrganisationId =
                    organisation.Id
            },

            new Department
            {
                Name = "Finance",

                OrganisationId =
                    organisation.Id
            },

            new Department
            {
                Name = "Administration",

                OrganisationId =
                    organisation.Id
            }
        );


        context.SaveChanges();
    }
}