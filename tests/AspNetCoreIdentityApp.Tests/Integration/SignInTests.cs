using AspNetCoreIdentityApp.Tests.Infrastructure;
using System.Net;

namespace AspNetCoreIdentityApp.Tests.Integration;

public class SignInTests : IClassFixture<IdentityAppFactory>
{
    private readonly IdentityAppFactory _factory;

    public SignInTests(IdentityAppFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Valid_credentials_sign_in_and_open_the_member_page()
    {
        var user = await TestUsers.CreateAsync(_factory.Services);
        var client = _factory.CreateBrowser();

        var response = await client.SignInAsync(user.Email, user.Password);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Member", response.Headers.Location?.OriginalString);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("UAppCookie="));

        var member = await client.GetAsync("/Member");
        Assert.Equal(HttpStatusCode.OK, member.StatusCode);
        Assert.Contains(user.UserName, await member.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Wrong_password_shows_an_error_and_counts_the_failure()
    {
        var user = await TestUsers.CreateAsync(_factory.Services);
        var client = _factory.CreateBrowser();

        var response = await client.SignInAsync(user.Email, "wrong-password");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("Email veya şifre yanlış", html);
        Assert.Contains("Başarısız giriş sayısı = 1", html);
    }

    [Fact]
    public async Task Account_is_locked_out_after_three_failed_attempts()
    {
        var user = await TestUsers.CreateAsync(_factory.Services);
        var client = _factory.CreateBrowser();

        for (var i = 0; i < 3; i++)
        {
            await client.SignInAsync(user.Email, "wrong-password");
        }

        // Even the correct password is refused while the lockout is active.
        var response = await client.SignInAsync(user.Email, user.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Çok fazla giriş denemesi", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));

        var stored = await TestUsers.FindByEmailAsync(_factory.Services, user.Email);
        Assert.True(stored!.LockoutEnd > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Local_return_url_is_honoured_after_sign_in()
    {
        var user = await TestUsers.CreateAsync(_factory.Services);
        var client = _factory.CreateBrowser();

        var response = await client.SignInAsync(user.Email, user.Password, returnUrl: "/Member/Claims");

        Assert.Equal("/Member/Claims", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task External_return_url_is_ignored_to_prevent_open_redirects()
    {
        var user = await TestUsers.CreateAsync(_factory.Services);
        var client = _factory.CreateBrowser();

        var response = await client.SignInAsync(user.Email, user.Password, returnUrl: "https://evil.example.com/");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Member", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        var user = await TestUsers.CreateAsync(_factory.Services);
        var client = await _factory.CreateBrowser().SignedInAsync(user);

        await client.GetAsync("/Member/Logout");
        var response = await client.GetAsync("/Member");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("http://localhost/Home/SignIn", response.Headers.Location?.ToString());
    }
}
