using Microsoft.AspNetCore.Identity;

namespace AspNetCoreIdentityApp.Core.Models
{
    public class AppUser : IdentityUser
    {
        public string? City { get; set; }
        public string? Picture { get; set; }
        public DateTime? BirthDay { get; set; }
        public Gender? Gender { get; set; }

        /// <summary>
        /// When the user opted in to commercial electronic messages (İYS / ETK).
        /// Null means no consent. Kept separate from the privacy notice, which is information, not consent.
        /// </summary>
        public DateTime? MarketingConsentAt { get; set; }
    }
}
