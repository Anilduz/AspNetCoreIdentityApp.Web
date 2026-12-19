using AspNetCoreIdentityApp.Core.Models;
using AspNetCoreIdentityApp.Core.OptionModels;
using AspNetCoreIdentityApp.Tests.Infrastructure;
using AspNetCoreIdentityApp.Web.Authorization;
using AspNetCoreIdentityApp.Web.Data;
using AspNetCoreIdentityApp.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;

namespace AspNetCoreIdentityApp.Tests.Integration;

public class DevelopmentSeedTests : IClassFixture<IdentityAppFactory>
{
    private readonly IdentityAppFactory _factory;

    public DevelopmentSeedTests(IdentityAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Seeding_without_an_admin_password_only_creates_roles()
    {
        using var scope = _factory.Services.CreateScope();
        var settings = new SeedSettings { AdminEmail = "nobody-admin@identityapp.test" };

        await DatabaseInitializer.SeedAsync(scope.ServiceProvider, settings, NullLogger.Instance);

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
        Assert.True(await roleManager.RoleExistsAsync(AppRoles.Admin));
        Assert.True(await roleManager.RoleExistsAsync(AppRoles.RoleAction));
        Assert.Null(await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(settings.AdminEmail));
    }

    [Fact]
    public async Task Seeded_admin_can_sign_in_and_open_the_admin_area_and_seeding_is_idempotent()
    {
        var settings = new SeedSettings
        {
            AdminUserName = "seedadmin",
            AdminEmail = "seed-admin@identityapp.test",
            AdminPassword = "Test-Only-Pass1"
        };

        using (var scope = _factory.Services.CreateScope())
        {
            await DatabaseInitializer.SeedAsync(scope.ServiceProvider, settings, NullLogger.Instance);
            await DatabaseInitializer.SeedAsync(scope.ServiceProvider, settings, NullLogger.Instance);
        }

        var client = _factory.CreateBrowser();
        var signIn = await client.SignInAsync(settings.AdminEmail, settings.AdminPassword);
        Assert.Equal(HttpStatusCode.Redirect, signIn.StatusCode);

        var adminPage = await client.GetAsync("/Admin/Home/UserList");
        Assert.Equal(HttpStatusCode.OK, adminPage.StatusCode);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(await adminPage.Content.ReadAsStringAsync(), settings.AdminEmail));
    }
}
