using AspNetCoreIdentityApp.Core.Models;
using AspNetCoreIdentityApp.Core.OptionModels;
using AspNetCoreIdentityApp.Web.Authorization;
using AspNetCoreIdentityApp.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AspNetCoreIdentityApp.Web.Data
{
    public static class DatabaseInitializer
    {
        /// <summary>
        /// Development helper: applies pending migrations and seeds roles plus a dev-only admin user.
        /// Controlled by <c>Database:MigrateOnStartup</c> and <c>Database:SeedOnStartup</c>, and never runs outside Development.
        /// </summary>
        public static async Task InitializeDevelopmentDatabaseAsync(this WebApplication app)
        {
            if (!app.Environment.IsDevelopment())
            {
                return;
            }

            await using var scope = app.Services.CreateAsyncScope();
            var services = scope.ServiceProvider;
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitializer));

            if (app.Configuration.GetValue("Database:MigrateOnStartup", false))
            {
                logger.LogInformation("Applying database migrations");
                await services.GetRequiredService<AppDbContext>().Database.MigrateAsync();
            }

            if (app.Configuration.GetValue("Database:SeedOnStartup", false))
            {
                await SeedAsync(services, services.GetRequiredService<IOptions<SeedSettings>>().Value, logger);
            }
        }

        public static async Task SeedAsync(IServiceProvider services, SeedSettings settings, ILogger logger)
        {
            var roleManager = services.GetRequiredService<RoleManager<AppRole>>();
            var userManager = services.GetRequiredService<UserManager<AppUser>>();

            foreach (var roleName in settings.Roles)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new AppRole { Name = roleName });
                }
            }

            if (string.IsNullOrWhiteSpace(settings.AdminPassword))
            {
                logger.LogInformation("Seed:AdminPassword is not set, skipping the development admin user");
                return;
            }

            if (await userManager.FindByEmailAsync(settings.AdminEmail) is not null)
            {
                return;
            }

            var admin = new AppUser
            {
                UserName = settings.AdminUserName,
                Email = settings.AdminEmail,
                EmailConfirmed = true,
                City = "ankara",
                BirthDay = new DateTime(1990, 1, 1)
            };

            var result = await userManager.CreateAsync(admin, settings.AdminPassword);
            if (!result.Succeeded)
            {
                logger.LogWarning("Could not create the development admin user: {Errors}",
                    string.Join(", ", result.Errors.Select(e => e.Description)));
                return;
            }

            await userManager.AddToRoleAsync(admin, AppRoles.Admin);
            logger.LogInformation("Created development admin user {Email}", settings.AdminEmail);
        }
    }
}
