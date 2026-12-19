using AspNetCoreIdentityApp.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace AspNetCoreIdentityApp.Tests.Unit;

public class PolicyHandlerTests
{
    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    private static readonly DateTimeOffset Now = new(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);

    private static async Task<bool> EvaluateAsync(IAuthorizationHandler handler, IAuthorizationRequirement requirement, params Claim[] claims)
    {
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        var context = new AuthorizationHandlerContext([requirement], user, null);
        await handler.HandleAsync(context);
        return context.HasSucceeded;
    }

    [Theory]
    [InlineData("2008-06-15", true)]  // turns 18 today
    [InlineData("2008-06-16", false)] // turns 18 tomorrow
    [InlineData("1980-01-01", true)]
    [InlineData("not-a-date", false)]
    public async Task Violence_requirement_checks_the_age_threshold(string birthDate, bool expected)
    {
        var handler = new ViolenceRequirementHandler(new FixedTimeProvider(Now));

        var succeeded = await EvaluateAsync(handler, new ViolenceRequirement(18), new Claim(AppClaimTypes.BirthDate, birthDate));

        Assert.Equal(expected, succeeded);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(-1, false)]
    public async Task Exchange_requirement_checks_the_expiry_date(int minutesFromNow, bool expected)
    {
        var handler = new ExchangeExpireRequirementHandler(new FixedTimeProvider(Now));
        var expiresAt = Now.AddMinutes(minutesFromNow).ToString("O");

        var succeeded = await EvaluateAsync(handler, new ExchangeExpireRequirement(), new Claim(AppClaimTypes.ExchangeExpireDate, expiresAt));

        Assert.Equal(expected, succeeded);
    }

    [Fact]
    public async Task Exchange_requirement_fails_without_the_claim()
    {
        var handler = new ExchangeExpireRequirementHandler(new FixedTimeProvider(Now));

        Assert.False(await EvaluateAsync(handler, new ExchangeExpireRequirement()));
    }
}
