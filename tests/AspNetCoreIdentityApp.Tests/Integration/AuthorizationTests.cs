using AspNetCoreIdentityApp.Tests.Infrastructure;
using AspNetCoreIdentityApp.Web.Authorization;
using System.Net;

namespace AspNetCoreIdentityApp.Tests.Integration;

public class AuthorizationTests : IClassFixture<IdentityAppFactory>
{
    private readonly IdentityAppFactory _factory;

    public AuthorizationTests(IdentityAppFactory factory)
    {
        _factory = factory;
    }

    private static void AssertAccessDenied(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("http://localhost/Member/AccessDenied", response.Headers.Location?.ToString());
    }

    private async Task<HttpResponseMessage> GetAsUserAsync(string url, string? city = null, DateTime? birthDay = null,
        string[]? roles = null, DateTimeOffset? exchangeExpiresAt = null)
    {
        var user = await TestUsers.CreateAsync(_factory.Services, city, birthDay, roles, exchangeExpiresAt);
        var client = await _factory.CreateBrowser().SignedInAsync(user);
        return await client.GetAsync(url);
    }

    [Theory]
    [InlineData("/Member")]
    [InlineData("/Member/Claims")]
    [InlineData("/Admin/Home/UserList")]
    public async Task Protected_pages_redirect_anonymous_users_to_sign_in(string url)
    {
        var response = await _factory.CreateBrowser().GetAsync(url);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("http://localhost/Home/SignIn?ReturnUrl=", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Admin_user_list_is_forbidden_for_regular_members()
    {
        AssertAccessDenied(await GetAsUserAsync("/Admin/Home/UserList"));
    }

    [Fact]
    public async Task Admin_user_list_is_available_to_admins()
    {
        var response = await GetAsUserAsync("/Admin/Home/UserList", roles: [AppRoles.Admin]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Role_action_members_can_manage_roles_but_cannot_assign_them()
    {
        var user = await TestUsers.CreateAsync(_factory.Services, roles: [AppRoles.RoleAction]);
        var client = await _factory.CreateBrowser().SignedInAsync(user);

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Admin/Roles")).StatusCode);
        AssertAccessDenied(await client.GetAsync($"/Admin/Roles/AssignRoleToUser/{user.Id}"));
    }

    [Theory]
    [InlineData("Ankara", HttpStatusCode.OK)]
    [InlineData("İstanbul", HttpStatusCode.Redirect)]
    [InlineData(null, HttpStatusCode.Redirect)]
    public async Task Ankara_page_requires_the_city_claim(string? city, HttpStatusCode expected)
    {
        var response = await GetAsUserAsync("/Member/AnkaraPage", city: city);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Exchange_page_is_open_while_the_trial_claim_is_valid()
    {
        var response = await GetAsUserAsync("/Member/ExchangePage", exchangeExpiresAt: DateTimeOffset.UtcNow.AddDays(3));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Exchange_page_is_closed_once_the_trial_expired()
    {
        AssertAccessDenied(await GetAsUserAsync("/Member/ExchangePage", exchangeExpiresAt: DateTimeOffset.UtcNow.AddDays(-1)));
    }

    [Fact]
    public async Task Violence_page_is_open_to_adults()
    {
        var response = await GetAsUserAsync("/Member/ViolencePage", birthDay: DateTime.UtcNow.AddYears(-30));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Violence_page_is_closed_to_minors_and_users_without_a_birth_date()
    {
        AssertAccessDenied(await GetAsUserAsync("/Member/ViolencePage", birthDay: DateTime.UtcNow.AddYears(-15)));
        AssertAccessDenied(await GetAsUserAsync("/Member/ViolencePage"));
    }

    [Fact]
    public async Task Claims_page_shows_profile_claims_from_the_cookie()
    {
        var response = await GetAsUserAsync("/Member/Claims", city: "Ankara", birthDay: new DateTime(1990, 5, 17));
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("ankara", html);
        Assert.Contains("1990-05-17", html);
    }
}
