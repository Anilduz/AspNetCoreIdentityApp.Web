using AspNetCoreIdentityApp.Tests.Infrastructure;
using AspNetCoreIdentityApp.Web.Controllers;
using Microsoft.AspNetCore.WebUtilities;
using System.Net;

namespace AspNetCoreIdentityApp.Tests.Integration;

public class PasswordResetTests : IClassFixture<IdentityAppFactory>
{
    private readonly IdentityAppFactory _factory;

    public PasswordResetTests(IdentityAppFactory factory)
    {
        _factory = factory;
    }

    private static Task<HttpResponseMessage> RequestResetAsync(HttpClient client, string email) =>
        client.SubmitFormAsync("/Home/ForgetPassword", new Dictionary<string, string> { ["Email"] = email });

    [Fact]
    public async Task Reset_link_from_email_sets_a_new_password()
    {
        var user = await TestUsers.CreateAsync(_factory.Services);
        var client = _factory.CreateBrowser();

        var response = await RequestResetAsync(client, user.Email);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var email = _factory.Emails.LastTo(user.Email);
        Assert.NotNull(email);
        var link = new Uri(email.Link);
        Assert.Equal("/Home/ResetPassword", link.AbsolutePath);

        const string newPassword = "Brand-New-Pass9";
        var resetResponse = await client.SubmitFormAsync(link.PathAndQuery, new Dictionary<string, string>
        {
            ["UserId"] = QueryHelpers.ParseQuery(link.Query)["userId"]!,
            ["Token"] = QueryHelpers.ParseQuery(link.Query)["token"]!,
            ["Password"] = newPassword,
            ["PasswordConfirm"] = newPassword
        }, postUrl: "/Home/ResetPassword");

        Assert.Equal(HttpStatusCode.Redirect, resetResponse.StatusCode);
        Assert.Equal("/Home/SignIn", resetResponse.Headers.Location?.OriginalString);

        var oldPasswordSignIn = await _factory.CreateBrowser().SignInAsync(user.Email, user.Password);
        Assert.Equal(HttpStatusCode.OK, oldPasswordSignIn.StatusCode);

        var newPasswordSignIn = await _factory.CreateBrowser().SignInAsync(user.Email, newPassword);
        Assert.Equal(HttpStatusCode.Redirect, newPasswordSignIn.StatusCode);
    }

    [Fact]
    public async Task Reset_page_renders_the_token_as_hidden_fields()
    {
        var html = await _factory.CreateBrowser().GetStringAsync("/Home/ResetPassword?userId=abc&token=xyz");

        Assert.Matches("<input[^>]*type=\"hidden\"[^>]*name=\"UserId\"[^>]*value=\"abc\"", html);
        Assert.Matches("<input[^>]*type=\"hidden\"[^>]*name=\"Token\"[^>]*value=\"xyz\"", html);
    }

    [Fact]
    public async Task Tampered_token_is_rejected()
    {
        var user = await TestUsers.CreateAsync(_factory.Services);
        var client = _factory.CreateBrowser();

        var response = await client.SubmitFormAsync("/Home/ResetPassword?userId=x&token=y", new Dictionary<string, string>
        {
            ["UserId"] = user.Id,
            ["Token"] = "not-a-real-token",
            ["Password"] = "Brand-New-Pass9",
            ["PasswordConfirm"] = "Brand-New-Pass9"
        }, postUrl: "/Home/ResetPassword");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("linki geçersiz", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));

        var signIn = await _factory.CreateBrowser().SignInAsync(user.Email, user.Password);
        Assert.Equal(HttpStatusCode.Redirect, signIn.StatusCode);
    }

    [Fact]
    public async Task Unknown_email_gets_the_same_answer_and_no_mail_is_sent()
    {
        var client = _factory.CreateBrowser();
        const string unknown = "nobody-here@identityapp.test";

        var response = await RequestResetAsync(client, unknown);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Null(_factory.Emails.LastTo(unknown));

        var page = await client.GetStringAsync(response.Headers.Location!.OriginalString);
        Assert.Contains(HomeController.ForgetPasswordMessage, WebUtility.HtmlDecode(page));
    }
}
