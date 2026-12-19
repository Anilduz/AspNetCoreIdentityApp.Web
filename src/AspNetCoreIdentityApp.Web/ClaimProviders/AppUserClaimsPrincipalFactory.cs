using AspNetCoreIdentityApp.Core.Models;
using AspNetCoreIdentityApp.Web.Authorization;
using AspNetCoreIdentityApp.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Security.Claims;

namespace AspNetCoreIdentityApp.Web.ClaimProviders
{
    /// <summary>
    /// Adds profile based claims (city, birth date) to the authentication cookie when the user signs in.
    /// Profile edits re-issue the cookie, so the claims stay in sync.
    /// </summary>
    public class AppUserClaimsPrincipalFactory : UserClaimsPrincipalFactory<AppUser, AppRole>
    {
        private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        public AppUserClaimsPrincipalFactory(UserManager<AppUser> userManager, RoleManager<AppRole> roleManager, IOptions<IdentityOptions> options)
            : base(userManager, roleManager, options)
        {
        }

        protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
        {
            var identity = await base.GenerateClaimsAsync(user);

            if (!string.IsNullOrWhiteSpace(user.City))
            {
                identity.AddClaim(new Claim(AppClaimTypes.City, user.City.Trim().ToLower(Turkish)));
            }

            if (user.BirthDay is { } birthDay)
            {
                identity.AddClaim(new Claim(AppClaimTypes.BirthDate, birthDay.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
            }

            return identity;
        }
    }
}
