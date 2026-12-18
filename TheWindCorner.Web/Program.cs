namespace TheWindCorner.Web
{
    using Microsoft.EntityFrameworkCore;

    using TheWindCorner.Data;
    using TheWindCorner.Data.Repositories;
    using TheWindCorner.Data.Repositories.Interfaces;
    using TheWindCorner.Web.Infrastructure.Extensions;
    using TheWindCorner.Web.ViewModels;
    using TheWindCorner.Services.AutoMapping;


    public class Program
    {
        public static async Task Main(string[] args)
        {
            WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            string connectionString = builder.Configuration
                .GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Connection string 'DefaultConnection' not found.");

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseSqlServer(connectionString);
            });

            builder.Services.AddScoped(
                typeof(IRepository<,>), typeof(BaseRepository<,>));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.ConfigureIdentity(builder.Configuration);

            builder.Services.RegisterApplicationServices();

            builder.Services.AddControllersWithViews();
            builder.Services.AddRazorPages();

            WebApplication app = builder.Build();

            if (app.Configuration.GetValue<bool>("ApplyMigrationsOnStartup"))
            {
                using IServiceScope scope = app.Services.CreateScope();

                ApplicationDbContext dbContext = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();

                await dbContext.Database.MigrateAsync();
            }

            await app.SeedIdentityAsync();

            await app.SeedDemoDataAsync();

            await app.SeedDefaultUserRolesAsync();

            AutoMapperConfig.RegisterMappings(typeof(ErrorViewModel).Assembly);

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseStatusCodePagesWithReExecute("/Error/{0}");

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.MapRazorPages();

            app.Run();
        }


    }
}