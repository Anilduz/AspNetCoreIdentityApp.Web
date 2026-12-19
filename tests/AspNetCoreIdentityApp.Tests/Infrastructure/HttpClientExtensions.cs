using System.Net;
using System.Text.RegularExpressions;

namespace AspNetCoreIdentityApp.Tests.Infrastructure;

public static partial class HttpClientExtensions
{
    [GeneratedRegex("<input[^>]*name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex AntiforgeryTokenRegex();

    /// <summary>Loads <paramref name="formPageUrl"/> and returns the antiforgery token rendered in its form.</summary>
    public static async Task<string> GetAntiforgeryTokenAsync(this HttpClient client, string formPageUrl)
    {
        var html = await client.GetStringAsync(formPageUrl);
        var match = AntiforgeryTokenRegex().Match(html);
        Assert.True(match.Success, $"No antiforgery token found on {formPageUrl}");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    /// <summary>Submits a form the way a browser would: GET the page for the token, then POST the fields.</summary>
    public static async Task<HttpResponseMessage> SubmitFormAsync(
        this HttpClient client, string formPageUrl, IDictionary<string, string> fields, string? postUrl = null)
    {
        var token = await client.GetAntiforgeryTokenAsync(formPageUrl);
        var content = new FormUrlEncodedContent(
            fields.Append(new KeyValuePair<string, string>("__RequestVerificationToken", token)));
        return await client.PostAsync(postUrl ?? formPageUrl, content);
    }

    public static Task<HttpResponseMessage> SignInAsync(this HttpClient client, string email, string password, string? returnUrl = null)
    {
        var postUrl = returnUrl is null ? "/Home/SignIn" : $"/Home/SignIn?returnUrl={Uri.EscapeDataString(returnUrl)}";
        return client.SubmitFormAsync("/Home/SignIn", new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["RememberMe"] = "false"
        }, postUrl);
    }

    public static async Task<HttpClient> SignedInAsync(this HttpClient client, TestUser user)
    {
        var response = await client.SignInAsync(user.Email, user.Password);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }
}
