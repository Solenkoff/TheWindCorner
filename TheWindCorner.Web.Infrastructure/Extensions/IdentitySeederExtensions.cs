namespace TheWindCorner.Web.Infrastructure.Extensions
{
    using Microsoft.AspNetCore.Builder;
    using Microsoft.Extensions.DependencyInjection;

    using TheWindCorner.Data.Seeding.Utilities;


    public static class IdentitySeederExtensions
    {
        public static async Task SeedIdentityAsync(this WebApplication app)
        {
            using IServiceScope scope = app.Services.CreateScope();

            await IdentitySeeder.SeedRolesAsync(scope.ServiceProvider);

            string? adminUserName =
                app.Configuration["Administrator:UserName"];

            string? adminEmail =
                app.Configuration["Administrator:Email"];

            string? adminPassword =
                app.Configuration["Administrator:Password"];

            if (!string.IsNullOrWhiteSpace(adminUserName) &&
                !string.IsNullOrWhiteSpace(adminEmail) &&
                !string.IsNullOrWhiteSpace(adminPassword))
            {
                await IdentitySeeder.SeedAdminUserAsync(
                    scope.ServiceProvider,
                    adminUserName,
                    adminEmail,
                    adminPassword);
            }

        }

        public static async Task SeedDefaultUserRolesAsync(this WebApplication app)
        {
            using IServiceScope scope = app.Services.CreateScope();

            await IdentitySeeder.SeedDefaultUserRolesAsync(
                scope.ServiceProvider);
        }

    }
}