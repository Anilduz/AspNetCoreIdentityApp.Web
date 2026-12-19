using AspNetCoreIdentityApp.Tests.Infrastructure;
using AspNetCoreIdentityApp.Web.Authorization;
using System.Globalization;
using System.Net;

namespace AspNetCoreIdentityApp.Tests.Integration;

public class RegistrationTests : IClassFixture<IdentityAppFactory>
{
    private readonly IdentityAppFactory _factory;

    public RegistrationTests(IdentityAppFactory factory)
    {
        _factory = factory;
    }

    private static Dictionary<string, string> SignUpForm(string userName, string? password = null, string? confirm = null, string? email = null) => new()
    {
        ["UserName"] = userName,
        ["Email"] = email ?? TestUsers.EmailFor(userName),
        ["Phone"] = "5551234567",
        ["Password"] = password ?? TestUsers.DefaultPassword,
        ["PasswordConfirm"] = confirm ?? password ?? TestUsers.DefaultPassword
    };

    [Fact]
    public async Task SignUp_form_links_the_privacy_notice_and_marketing_consent_is_optional_and_unchecked()
    {
        var html = await _factory.CreateBrowser().GetStringAsync("/Home/SignUp");

        Assert.Contains("href=\"/Home/Privacy\"", html);
        Assert.Contains("Aydınlatma Metni", html);

        var checkbox = System.Text.RegularExpressions.Regex.Match(html, "<input[^>]*name=\"MarketingConsent\"[^>]*>").Value;
        Assert.NotEmpty(checkbox);
        Assert.DoesNotMatch(@"\schecked(\s|=|>|/)", checkbox);
        Assert.DoesNotMatch(@"\srequired(\s|=|>|/)", checkbox);
    }

    [Fact]
    public async Task SignUp_creates_user_without_marketing_consent_and_grants_exchange_trial()
    {
        var client = _factory.CreateBrowser();
        var userName = TestUsers.NewUserName();

        var response = await client.SubmitFormAsync("/Home/SignUp", SignUpForm(userName));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Home/SignUp", response.Headers.Location?.OriginalString);

        var user = await TestUsers.FindByEmailAsync(_factory.Services, TestUsers.EmailFor(userName));
        Assert.NotNull(user);
        Assert.Null(user.MarketingConsentAt);

        var claims = await TestUsers.GetClaimsAsync(_factory.Services, user.Email!);
        var exchange = Assert.Single(claims, c => c.Type == AppClaimTypes.ExchangeExpireDate);
        var expiresAt = DateTimeOffset.Parse(exchange.Value, CultureInfo.InvariantCulture);
        Assert.InRange(expiresAt, DateTimeOffset.UtcNow.AddDays(9), DateTimeOffset.UtcNow.AddDays(11));
    }

    [Fact]
    public async Task SignUp_records_when_marketing_consent_was_given()
    {
        var client = _factory.CreateBrowser();
        var userName = TestUsers.NewUserName();
        var form = SignUpForm(userName);
        form["MarketingConsent"] = "true";

        var before = DateTime.UtcNow.AddSeconds(-1);
        await client.SubmitFormAsync("/Home/SignUp", form);

        var user = await TestUsers.FindByEmailAsync(_factory.Services, TestUsers.EmailFor(userName));
        Assert.NotNull(user?.MarketingConsentAt);
        Assert.True(user.MarketingConsentAt >= before);
    }

    [Fact]
    public async Task SignUp_with_mismatched_passwords_does_not_create_user()
    {
        var client = _factory.CreateBrowser();
        var userName = TestUsers.NewUserName();

        var response = await client.SubmitFormAsync("/Home/SignUp", SignUpForm(userName, "Str0ng-Secret!", "Different-1"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("şifreler uyuşmuyor", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
        Assert.Null(await TestUsers.FindByEmailAsync(_factory.Services, TestUsers.EmailFor(userName)));
    }

    [Fact]
    public async Task SignUp_with_an_email_that_is_already_registered_is_rejected()
    {
        var existing = await TestUsers.CreateAsync(_factory.Services);
        var client = _factory.CreateBrowser();

        var response = await client.SubmitFormAsync("/Home/SignUp", SignUpForm(TestUsers.NewUserName(), email: existing.Email));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("daha önceden kullanıcı oluşturulmuştur", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task SignUp_runs_the_custom_password_validator()
    {
        var client = _factory.CreateBrowser();
        var userName = TestUsers.NewUserName();

        var response = await client.SubmitFormAsync("/Home/SignUp", SignUpForm(userName, password: "123456789"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("ardışık sayı", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
        Assert.Null(await TestUsers.FindByEmailAsync(_factory.Services, TestUsers.EmailFor(userName)));
    }
}
