using AspNetCoreIdentityApp.Core.Models;
using AspNetCoreIdentityApp.Web.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;

namespace AspNetCoreIdentityApp.Tests.Infrastructure;

public sealed record TestUser(string Id, string UserName, string Email, string Password);

public static class TestUsers
{
    public const string DefaultPassword = "Str0ng-Secret!";

    /// <summary>Unique lowercase user name that satisfies the app's allowed character set.</summary>
    public static string NewUserName() => "user_" + Guid.NewGuid().ToString("N")[..10].Replace('q', 'a');

    /// <summary>The custom password validator requires e-mails longer than 15 characters.</summary>
    public static string EmailFor(string userName) => $"{userName}@identityapp.test";

    public static async Task<TestUser> CreateAsync(
        IServiceProvider rootServices,
        string? city = null,
        DateTime? birthDay = null,
        string[]? roles = null,
        DateTimeOffset? exchangeExpiresAt = null)
    {
        using var scope = rootServices.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

        var userName = NewUserName();
        var user = new AppUser
        {
            UserName = userName,
            Email = EmailFor(userName),
            PhoneNumber = "5550000000",
            City = city,
            BirthDay = birthDay
        };

        var result = await userManager.CreateAsync(user, DefaultPassword);
        Assert.True(result.Succeeded, string.Join(", ", result.Errors.Select(e => e.Description)));

        foreach (var role in roles ?? [])
        {
            await userManager.AddToRoleAsync(user, role);
        }

        if (exchangeExpiresAt is { } expires)
        {
            await userManager.AddClaimAsync(user, new Claim(AppClaimTypes.ExchangeExpireDate, expires.ToString("O")));
        }

        return new TestUser(user.Id, userName, user.Email, DefaultPassword);
    }

    public static async Task<AppUser?> FindByEmailAsync(IServiceProvider rootServices, string email)
    {
        using var scope = rootServices.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        return await userManager.FindByEmailAsync(email);
    }

    public static async Task<IList<Claim>> GetClaimsAsync(IServiceProvider rootServices, string email)
    {
        using var scope = rootServices.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = await userManager.FindByEmailAsync(email);
        return await userManager.GetClaimsAsync(user!);
    }
}
