namespace TheWindCorner.Web.Infrastructure.Extensions
{
    using Microsoft.AspNetCore.Identity;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;

    using TheWindCorner.Data;
    using TheWindCorner.Data.Models.User;
    using TheWindCorner.Services.Core;
    using TheWindCorner.Services.Core.Contracts;
    using TheWindCorner.Services.Core.Data.Shared.Contracts;
    using TheWindCorner.Web.Infrastructure.Storage;

    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection ConfigureIdentity(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(cfg =>
            {
                cfg.Password.RequireDigit =
                    configuration.GetValue<bool>("Identity:Password:RequireDigit");

                cfg.Password.RequireLowercase =
                    configuration.GetValue<bool>("Identity:Password:RequireLowercase");

                cfg.Password.RequireUppercase =
                    configuration.GetValue<bool>("Identity:Password:RequireUppercase");

                cfg.Password.RequireNonAlphanumeric =
                    configuration.GetValue<bool>("Identity:Password:RequireNonAlphanumeric");

                cfg.Password.RequiredLength =
                    configuration.GetValue<int>("Identity:Password:RequiredLength");

                cfg.Password.RequiredUniqueChars =
                    configuration.GetValue<int>("Identity:Password:RequiredUniqueChars");

                cfg.SignIn.RequireConfirmedAccount =
                    configuration.GetValue<bool>("Identity:SignIn:RequireConfirmedAccount");

                cfg.SignIn.RequireConfirmedEmail =
                    configuration.GetValue<bool>("Identity:SignIn:RequireConfirmedEmail");

                cfg.User.RequireUniqueEmail =
                    configuration.GetValue<bool>("Identity:User:RequireUniqueEmail");

                cfg.User.AllowedUserNameCharacters =
                    configuration.GetValue<string>("Identity:User:AllowedUserNameCharacters")!;
            })
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultUI()
                .AddDefaultTokenProviders();

            return services;
        }

        public static IServiceCollection RegisterApplicationServices(
            this IServiceCollection services)
        {
            services.AddScoped<IItemService, ItemService>();

            services.AddScoped<IImageStorageService, LocalImageStorageService>();

            services.AddScoped<IWantedItemService, WantedItemService>();

            services.AddScoped<IEventService, EventService>();

            services.AddScoped<IBlogPostService, BlogPostService>();


            return services;
        }



    }
}