using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace InventoryManagementSystem.Authorization
{
    public class PermissionHandler
        : AuthorizationHandler<PermissionRequirement>
    {
        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            PermissionRequirement requirement)
        {
            // =====================================================
            // CHECK ACCOUNT TYPE
            // =====================================================

            string? accountType =
                context.User.FindFirstValue("AccountType");


            // =====================================================
            // CHECK ROLE
            // =====================================================

            string? role =
                context.User.FindFirstValue(
                    ClaimTypes.Role);


            // =====================================================
            // ASSET MANAGER = FULL SYSTEM ACCESS
            // =====================================================

            if (accountType == "AssetManager" ||
                role == "Asset Manager")
            {
                context.Succeed(requirement);

                return Task.CompletedTask;
            }


            // =====================================================
            // OTHER USERS
            // CHECK SPECIFIC PERMISSION
            // =====================================================

            bool hasPermission =
                context.User.HasClaim(
                    "Permission",
                    requirement.Permission);


            if (hasPermission)
            {
                context.Succeed(requirement);
            }


            return Task.CompletedTask;
        }
    }
}