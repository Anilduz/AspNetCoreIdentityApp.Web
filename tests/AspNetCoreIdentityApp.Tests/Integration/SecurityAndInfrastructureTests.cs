using AspNetCoreIdentityApp.Tests.Infrastructure;
using System.Net;

namespace AspNetCoreIdentityApp.Tests.Integration;

public class SecurityAndInfrastructureTests : IClassFixture<IdentityAppFactory>
{
    private readonly IdentityAppFactory _factory;

    public SecurityAndInfrastructureTests(IdentityAppFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/Home/SignIn")]
    [InlineData("/Home/SignUp")]
    [InlineData("/Home/ForgetPassword")]
    public async Task Posts_without_an_antiforgery_token_are_rejected(string url)
    {
        var client = _factory.CreateBrowser();
        var content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "someone@identityapp.test",
            ["Password"] = "whatever"
        });

        var response = await client.PostAsync(url, content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Antiforgery_token_from_another_session_is_rejected()
    {
        var token = await _factory.CreateBrowser().GetAntiforgeryTokenAsync("/Home/SignIn");
        var otherClient = _factory.CreateBrowser();

        var response = await otherClient.PostAsync("/Home/SignIn", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = "someone@identityapp.test",
            ["Password"] = "whatever",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Health_endpoint_reports_healthy_database()
    {
        var response = await _factory.CreateBrowser().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Privacy_notice_is_public_and_marked_as_a_template()
    {
        var response = await _factory.CreateBrowser().GetAsync("/Home/Privacy");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("template-warning", html);
        Assert.Contains("KVKK", html);
    }

    [Fact]
    public async Task Sign_in_page_does_not_prefill_credentials()
    {
        var html = await _factory.CreateBrowser().GetStringAsync("/Home/SignIn");

        Assert.DoesNotMatch("<input[^>]*name=\"Email\"[^>]*value=\"[^\"]+\"", html);
        Assert.DoesNotMatch("<input[^>]*name=\"Password\"[^>]*value=\"[^\"]+\"", html);
    }
}
