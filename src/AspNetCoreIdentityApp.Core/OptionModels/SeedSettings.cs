namespace AspNetCoreIdentityApp.Core.OptionModels
{
    /// <summary>
    /// Development-only seed data. The admin user is created only when a password is configured,
    /// and the seeder runs only in the Development environment.
    /// </summary>
    public class SeedSettings
    {
        public string[] Roles { get; set; } = ["admin", "role-action"];
        public string AdminUserName { get; set; } = "admin";
        public string AdminEmail { get; set; } = "admin@identityapp.local";
        public string? AdminPassword { get; set; }
    }
}
