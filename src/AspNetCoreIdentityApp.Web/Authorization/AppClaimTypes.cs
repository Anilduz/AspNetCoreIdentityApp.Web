namespace AspNetCoreIdentityApp.Web.Authorization
{
    public static class AppClaimTypes
    {
        public const string City = "city";
        public const string BirthDate = "birthdate";
        public const string ExchangeExpireDate = "ExchangeExpireDate";
    }

    public static class AppPolicies
    {
        /// <summary>Only members whose profile city is Ankara.</summary>
        public const string Ankara = "AnkaraPolicy";

        /// <summary>Members whose free "exchange" trial claim has not expired yet.</summary>
        public const string Exchange = "ExchangePolicy";

        /// <summary>Members aged 18 or older (based on the birth date claim).</summary>
        public const string Violence = "ViolencePolicy";
    }

    public static class AppRoles
    {
        public const string Admin = "admin";
        public const string RoleAction = "role-action";
    }
}
