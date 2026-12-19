using AspNetCoreIdentityApp.Core.Models;
using AspNetCoreIdentityApp.Core.OptionModels;
using AspNetCoreIdentityApp.Service.Services;
using AspNetCoreIdentityApp.Web.Authorization;
using AspNetCoreIdentityApp.Web.ClaimProviders;
using AspNetCoreIdentityApp.Web.CustomValidations;
using AspNetCoreIdentityApp.Web.Localization;
using AspNetCoreIdentityApp.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace AspNetCoreIdentityApp.Web.Extensions
{
    public static class StartupExtensions
    {
        public static void AddIdentityWithExt(this IServiceCollection services)
        {
            services.Configure<DataProtectionTokenProviderOptions>(opt =>
            {
                opt.TokenLifespan = TimeSpan.FromHours(2);
            });

            services.AddIdentity<AppUser, AppRole>(options =>
            {
                options.User.AllowedUserNameCharacters = "abcdefghijklmnoprstuvwxyz1234567890_";
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 6;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireDigit = false;

                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(3);
                options.Lockout.MaxFailedAccessAttempts = 3;
            })
            .AddUserValidator<UserValidator>()
            .AddPasswordValidator<PasswordValidator>()
            .AddErrorDescriber<LocalizationIdentityErrorDescriber>()
            .AddClaimsPrincipalFactory<AppUserClaimsPrincipalFactory>()
            .AddDefaultTokenProviders()
            .AddEntityFrameworkStores<AppDbContext>();
        }

        public static void AddAppAuthorization(this IServiceCollection services)
        {
            services.AddSingleton(TimeProvider.System);
            services.AddScoped<IAuthorizationHandler, ExchangeExpireRequirementHandler>();
            services.AddScoped<IAuthorizationHandler, ViolenceRequirementHandler>();

            services.AddAuthorizationBuilder()
                .AddPolicy(AppPolicies.Ankara, policy => policy.RequireClaim(AppClaimTypes.City, "ankara"))
                .AddPolicy(AppPolicies.Exchange, policy => policy.AddRequirements(new ExchangeExpireRequirement()))
                .AddPolicy(AppPolicies.Violence, policy => policy.AddRequirements(new ViolenceRequirement(thresholdAge: 18)));
        }

        /// <summary>
        /// Registers the e-mail sender selected by <c>EmailSettings:DeliveryMethod</c>:
        /// <c>PickupDirectory</c> (writes .html files locally, default in Development) or <c>Smtp</c>.
        /// </summary>
        public static void AddEmailSender(this IServiceCollection services, IConfiguration configuration)
        {
            var section = configuration.GetSection("EmailSettings");
            services.Configure<EmailSettings>(section);

            var method = section.GetValue(nameof(EmailSettings.DeliveryMethod), EmailDeliveryMethod.Smtp);
            if (method == EmailDeliveryMethod.PickupDirectory)
            {
                services.AddScoped<IEmailService, PickupDirectoryEmailService>();
            }
            else
            {
                services.AddScoped<IEmailService, EmailService>();
            }
        }
    }
}
