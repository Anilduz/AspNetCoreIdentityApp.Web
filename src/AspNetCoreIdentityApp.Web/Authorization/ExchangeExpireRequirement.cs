using Microsoft.AspNetCore.Authorization;
using System.Globalization;

namespace AspNetCoreIdentityApp.Web.Authorization
{
    /// <summary>Succeeds while the user's <c>ExchangeExpireDate</c> claim is in the future.</summary>
    public class ExchangeExpireRequirement : IAuthorizationRequirement
    {
    }

    public class ExchangeExpireRequirementHandler : AuthorizationHandler<ExchangeExpireRequirement>
    {
        private readonly TimeProvider _timeProvider;

        public ExchangeExpireRequirementHandler(TimeProvider timeProvider)
        {
            _timeProvider = timeProvider;
        }

        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ExchangeExpireRequirement requirement)
        {
            var claim = context.User.FindFirst(AppClaimTypes.ExchangeExpireDate);
            if (claim is not null
                && DateTimeOffset.TryParse(claim.Value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var expiresAt)
                && expiresAt > _timeProvider.GetUtcNow())
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}
