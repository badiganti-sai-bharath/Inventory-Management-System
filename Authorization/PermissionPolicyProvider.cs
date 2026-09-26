using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace InventoryManagementSystem.Authorization
{
    public class PermissionPolicyProvider
        : DefaultAuthorizationPolicyProvider
    {
        public const string PolicyPrefix = "Permission:";

        public PermissionPolicyProvider(
            IOptions<AuthorizationOptions> options)
            : base(options)
        {
        }

        public override async Task<AuthorizationPolicy?>
            GetPolicyAsync(string policyName)
        {
            // =====================================================
            // CHECK FOR CUSTOM PERMISSION POLICY
            // =====================================================

            if (policyName.StartsWith(
                PolicyPrefix,
                StringComparison.OrdinalIgnoreCase))
            {
                // Remove "Permission:" from the policy name.
                //
                // Example:
                //
                // Permission:Asset.View
                //
                // becomes:
                //
                // Asset.View

                string permission =
                    policyName.Substring(
                        PolicyPrefix.Length);


                // =================================================
                // CREATE AUTHORIZATION POLICY
                // =================================================

                return new AuthorizationPolicyBuilder()
                    .AddRequirements(
                        new PermissionRequirement(
                            permission))
                    .Build();
            }


            // =====================================================
            // NORMAL ASP.NET CORE POLICIES
            // =====================================================

            return await base.GetPolicyAsync(
                policyName);
        }
    }
}