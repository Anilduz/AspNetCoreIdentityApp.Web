using AspNetCoreIdentityApp.Core.Models;
using AspNetCoreIdentityApp.Core.OptionModels;
using AspNetCoreIdentityApp.Service.Services;
using AspNetCoreIdentityApp.Web.Data;
using AspNetCoreIdentityApp.Web.Extensions;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
var configuration = builder.Configuration;

var facebookAppId = configuration["Authentication:Facebook:AppId"];
var facebookAppSecret = configuration["Authentication:Facebook:AppSecret"];
var authentication = services.AddAuthentication();
if (!string.IsNullOrWhiteSpace(facebookAppId) && !string.IsNullOrWhiteSpace(facebookAppSecret))
{
    authentication.AddFacebook(opts =>
    {
        opts.AppId = facebookAppId;
        opts.AppSecret = facebookAppSecret;
    });
}

services.AddControllersWithViews(options =>
{
    // Every unsafe (POST/PUT/DELETE) request must carry a valid antiforgery token.
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

services.AddEmailSender(configuration);
services.Configure<SeedSettings>(configuration.GetSection("Seed"));
services.AddScoped<IMemberService, MemberService>();

services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(configuration.GetConnectionString("SqlCon"), sql =>
    {
        sql.MigrationsAssembly("AspNetCoreIdentityApp.Repository");
        sql.EnableRetryOnFailure();
    });
});

services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");

services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.FromMinutes(30));

services.AddIdentityWithExt();
services.AddAppAuthorization();
services.AddSingleton<IFileProvider>(builder.Environment.ContentRootFileProvider);

services.ConfigureApplicationCookie(opt =>
{
    opt.Cookie.Name = "UAppCookie";
    opt.Cookie.HttpOnly = true;
    opt.LoginPath = new PathString("/Home/SignIn");
    opt.LogoutPath = new PathString("/Member/Logout");
    opt.AccessDeniedPath = new PathString("/Member/AccessDenied");
    opt.ExpireTimeSpan = TimeSpan.FromDays(60);
    opt.SlidingExpiration = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

await app.InitializeDevelopmentDatabaseAsync();

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health", new HealthCheckOptions { AllowCachingResponses = false });

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();

public partial class Program;
