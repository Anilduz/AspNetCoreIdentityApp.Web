using Microsoft.AspNetCore.Authorization;
using System.Globalization;

namespace AspNetCoreIdentityApp.Web.Authorization
{
    /// <summary>Succeeds when the user's birth date claim says they are at least <see cref="ThresholdAge"/> years old.</summary>
    public class ViolenceRequirement : IAuthorizationRequirement
    {
        public ViolenceRequirement(int thresholdAge)
        {
            ThresholdAge = thresholdAge;
        }

        public int ThresholdAge { get; }
    }

    public class ViolenceRequirementHandler : AuthorizationHandler<ViolenceRequirement>
    {
        private readonly TimeProvider _timeProvider;

        public ViolenceRequirementHandler(TimeProvider timeProvider)
        {
            _timeProvider = timeProvider;
        }

        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ViolenceRequirement requirement)
        {
            var claim = context.User.FindFirst(AppClaimTypes.BirthDate);
            if (claim is not null
                && DateOnly.TryParseExact(claim.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var birthDate))
            {
                var today = DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);
                if (birthDate.AddYears(requirement.ThresholdAge) <= today)
                {
                    context.Succeed(requirement);
                }
            }

            return Task.CompletedTask;
        }
    }
}
