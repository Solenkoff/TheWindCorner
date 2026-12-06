namespace TheWindCorner.Data.Seeding.Utilities
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.Extensions.DependencyInjection;

    using TheWindCorner.Data.Models.User;

    using static TheWindCorner.Common.RoleConstants;

    public static class IdentitySeeder
    {
        public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
        {
            RoleManager<IdentityRole<Guid>> roleManager =
                serviceProvider
                    .GetRequiredService<RoleManager<IdentityRole<Guid>>>();

            string[] roles =
            {
                UserRoleName,
                ModeratorRoleName,
                AdminRoleName
            };

            foreach (string rolrName in roles)
            {
                if (await roleManager.RoleExistsAsync(rolrName))
                {
                    continue;
                }

                IdentityResult result = await roleManager
                    .CreateAsync(new IdentityRole<Guid>(rolrName));

                EnsureSuccess(result, $"Create role '{rolrName}'");
            }
        }


        public static async Task SeedAdminUserAsync(
            IServiceProvider serviceProvider,
            string adminUserName,
            string adminEmail,
            string adminPassword)
        {
            UserManager<ApplicationUser> userManager = serviceProvider
                    .GetRequiredService<UserManager<ApplicationUser>>();

            ApplicationUser? adminUser = await userManager.FindByEmailAsync(adminEmail);

            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminUserName,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                IdentityResult result = await userManager
                    .CreateAsync(adminUser, adminPassword);

                EnsureSuccess(result, "Create administrator");
            }
            else if (!await userManager.IsInRoleAsync(adminUser, AdminRoleName))
            {
                throw new InvalidOperationException(
                    "The configured administrator email belongs " +
                    "to an existing non-admin account.");
            }

            if (!await userManager.IsInRoleAsync(adminUser, AdminRoleName))
            {
                IdentityResult result = await userManager
                    .AddToRoleAsync(adminUser, AdminRoleName);

                EnsureSuccess(result, "Assign administrstor role");
            }
        }

        public static async Task SeedDefaultUserRolesAsync(IServiceProvider serviceProvider)
        {
            UserManager<ApplicationUser> userManager = 
                serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            List<ApplicationUser> users = await userManager.Users
                .Where(u => !u.IsDeleted)
                .ToListAsync();

            foreach (ApplicationUser user in users)
            {
                IList<string> roles = await userManager.GetRolesAsync(user);

                if (roles.Count > 0)
                {
                    continue;
                }

                IdentityResult result = await userManager.AddToRoleAsync(user, UserRoleName);

                EnsureSuccess(
                    result,
                    $"Assign default role to user '{user.UserName}'");
            }
        }


        private static void EnsureSuccess(IdentityResult result, string operation)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"{operation} failed: " 
                    + string.Join("; ", result.Errors.Select(e => e.Description)));

            }
        }

    }
}