namespace TheWindCorner.Web.Infrastructure.Extensions
{
    using Microsoft.AspNetCore.Builder;
    using Microsoft.AspNetCore.Identity;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;

    using TheWindCorner.Data;
    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Data.Seeding;

    public static class WebApplicationExtensions
    {
        public static async Task SeedDemoDataAsync(
            this WebApplication app)
        {
            if (!app.Environment.IsDevelopment() ||
                !app.Configuration.GetValue<bool>("Seeding:EnableDemoData"))
            {
                return;
            }

            using IServiceScope scope = app.Services.CreateScope();

            ApplicationDbContext dbContext = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            UserManager<ApplicationUser> userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            string password = app.Configuration["Seeding:DemoUserPassword"]
                ?? throw new InvalidOperationException(
                    "Demo user password is not configured.");

            await DemoDataSeeder.SeedAsync(dbContext, userManager, password);
        }
    }
}