using AspNetCoreIdentityApp.Core.Models;
using AspNetCoreIdentityApp.Tests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using Testcontainers.MsSql;

namespace AspNetCoreIdentityApp.Tests.Integration;

/// <summary>
/// Runs against a real SQL Server in Docker (Testcontainers): verifies the EF Core migrations
/// and the Development start-up path used by docker compose (migrate + seed the dev admin).
/// </summary>
[Trait("Category", "Docker")]
public class SqlServerTests : IAsyncLifetime
{
    private readonly MsSqlContainer _sqlServer = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public Task InitializeAsync() => _sqlServer.StartAsync();

    public Task DisposeAsync() => _sqlServer.DisposeAsync().AsTask();

    private string ConnectionString(string database) =>
        new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(_sqlServer.GetConnectionString()) { InitialCatalog = database }.ConnectionString;

    [Fact]
    public async Task Migrations_apply_cleanly_and_match_the_model()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(ConnectionString("MigrationsCheck"), sql => sql.MigrationsAssembly("AspNetCoreIdentityApp.Repository"))
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.MigrateAsync();

        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        Assert.False(context.Database.HasPendingModelChanges());
        Assert.Contains(await context.Database.GetAppliedMigrationsAsync(), m => m.EndsWith("_AddMarketingConsent"));
    }

    [Fact]
    public async Task Development_startup_migrates_seeds_and_lets_the_dev_admin_sign_in()
    {
        const string adminEmail = "admin@identityapp.local";
        const string adminPassword = "Container-Test-7";

        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:SqlCon", ConnectionString("IdentityDb"));
            builder.UseSetting("Seed:AdminEmail", adminEmail);
            builder.UseSetting("Seed:AdminPassword", adminPassword);
            builder.UseSetting("EmailSettings:PickupDirectory", Path.Combine(Path.GetTempPath(), "identityapp-mail-tests"));
        });

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);

        var signIn = await client.SignInAsync(adminEmail, adminPassword);
        Assert.Equal(HttpStatusCode.Redirect, signIn.StatusCode);

        var adminPage = await client.GetAsync("/Admin/Home/UserList");
        Assert.Equal(HttpStatusCode.OK, adminPage.StatusCode);

        using var scope = factory.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.GetPendingMigrationsAsync());
    }
}
