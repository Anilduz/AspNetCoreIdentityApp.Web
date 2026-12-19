using AspNetCoreIdentityApp.Core.Models;
using AspNetCoreIdentityApp.Core.ViewModels;
using AspNetCoreIdentityApp.Service.Services;
using AspNetCoreIdentityApp.Web.Authorization;
using AspNetCoreIdentityApp.Web.Extensions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;

namespace AspNetCoreIdentityApp.Web.Controllers
{
    public class HomeController : Controller
    {
        public const string ForgetPasswordMessage =
            "Bu e-posta adresine kayıtlı bir hesap varsa şifre yenileme linki gönderilmiştir.";

        private readonly ILogger<HomeController> _logger;
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IEmailService _emailService;
        private readonly TimeProvider _timeProvider;

        public HomeController(ILogger<HomeController> logger, UserManager<AppUser> userManager, SignInManager<AppUser> signInManager,
            IEmailService emailService, TimeProvider timeProvider)
        {
            _logger = logger;
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
            _timeProvider = timeProvider;
        }

        public IActionResult Index()
        {
            if (User.Identity!.IsAuthenticated)
            {
                return RedirectToAction("Index", "Member");
            }
            return View();
        }

        /// <summary>KVKK privacy notice (aydınlatma metni). Public, linked from the sign-up form.</summary>
        public IActionResult Privacy()
        {
            return View();
        }

        public IActionResult SignUp()
        {
            return View();
        }

        public IActionResult SignIn()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SignIn(SignInViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
            {
                return View();
            }

            returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action("Index", "Member");

            var hasUser = await _userManager.FindByEmailAsync(model.Email);
            if (hasUser == null)
            {
                ModelState.AddModelError(string.Empty, "Email veya şifre yanlış");
                return View();
            }

            var signInResult = await _signInManager.PasswordSignInAsync(hasUser, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (signInResult.Succeeded)
            {
                return LocalRedirect(returnUrl!);
            }

            if (signInResult.IsLockedOut)
            {
                ModelState.AddModelErrorList(new List<string> { "Çok fazla giriş denemesi yaptınız, 3 dakika boyunca giriş yapamazsınız." });
                return View();
            }

            ModelState.AddModelErrorList(new List<string>
            {
                "Email veya şifre yanlış",
                $"Başarısız giriş sayısı = {await _userManager.GetAccessFailedCountAsync(hasUser)}"
            });
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SignUp(SignUpViewModel request)
        {
            if (!ModelState.IsValid)
            {
                return View();
            }

            var user = new AppUser
            {
                UserName = request.UserName,
                PhoneNumber = request.Phone,
                Email = request.Email,
                MarketingConsentAt = request.MarketingConsent ? _timeProvider.GetUtcNow().UtcDateTime : null
            };

            var identityResult = await _userManager.CreateAsync(user, request.PasswordConfirm!);
            if (!identityResult.Succeeded)
            {
                ModelState.AddModelErrorList(identityResult.Errors);
                return View();
            }

            // Every new member gets a 10 day free trial of the "exchange" page (see ExchangePolicy).
            var exchangeExpireDate = _timeProvider.GetUtcNow().AddDays(10).ToString("O", CultureInfo.InvariantCulture);
            await _userManager.AddClaimAsync(user, new Claim(AppClaimTypes.ExchangeExpireDate, exchangeExpireDate));

            TempData["SuccessMessage"] = "Üyelik kayıt işlemi başarıyla gerçekleşmiştir.";
            return RedirectToAction(nameof(SignUp));
        }

        public IActionResult ForgetPassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ForgetPassword(ForgetPasswordViewModel req)
        {
            if (!ModelState.IsValid)
            {
                return View();
            }

            var hasUser = await _userManager.FindByEmailAsync(req.Email!);
            if (hasUser != null)
            {
                var passwordResetToken = await _userManager.GeneratePasswordResetTokenAsync(hasUser);
                var passwordResetLink = Url.Action(nameof(ResetPassword), "Home",
                    new { userId = hasUser.Id, token = passwordResetToken }, HttpContext.Request.Scheme);

                await _emailService.SendResetPasswordEmail(passwordResetLink!, hasUser.Email!);
            }
            else
            {
                _logger.LogInformation("Password reset requested for an unknown e-mail address");
            }

            // Same answer whether or not the account exists, so the form cannot be used to enumerate users.
            TempData["success"] = ForgetPasswordMessage;
            return RedirectToAction(nameof(ForgetPassword));
        }

        public IActionResult ResetPassword(string userId, string token)
        {
            return View(new ResetPasswordViewModel { UserId = userId, Token = token });
        }

        [HttpPost]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel request)
        {
            if (!ModelState.IsValid)
            {
                return View(request);
            }

            var hasUser = await _userManager.FindByIdAsync(request.UserId!);
            if (hasUser == null)
            {
                ModelState.AddModelError(string.Empty, "Şifre yenileme linki geçersiz.");
                return View(request);
            }

            var result = await _userManager.ResetPasswordAsync(hasUser, request.Token!, request.Password!);
            if (!result.Succeeded)
            {
                ModelState.AddModelErrorList(result.Errors);
                return View(request);
            }

            TempData["SuccessMessage"] = "Şifreniz başarıyla yenilenmiştir!";
            return RedirectToAction(nameof(SignIn));
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult FacebookLogin(string? returnUrl = null)
        {
            var redirectUrl = Url.Action(nameof(ExternalResponse), "Home", new { returnUrl })!;
            var properties = _signInManager.ConfigureExternalAuthenticationProperties("Facebook", redirectUrl);
            return new ChallengeResult("Facebook", properties);
        }

        public async Task<IActionResult> ExternalResponse(string? returnUrl = null)
        {
            returnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : "/";

            var info = await _signInManager.GetExternalLoginInfoAsync();
            if (info == null)
            {
                return RedirectToAction(nameof(SignIn));
            }

            var result = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: true);
            if (result.Succeeded)
            {
                return LocalRedirect(returnUrl);
            }

            var email = info.Principal.FindFirstValue(ClaimTypes.Email);
            var externalUserId = info.Principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var name = info.Principal.FindFirstValue(ClaimTypes.Name);

            var user = new AppUser
            {
                Email = email,
                UserName = name != null
                    ? name.Replace(' ', '_').ToLowerInvariant() + externalUserId[..Math.Min(5, externalUserId.Length)]
                    : email
            };

            var createResult = await _userManager.CreateAsync(user);
            if (createResult.Succeeded)
            {
                var loginResult = await _userManager.AddLoginAsync(user, info);
                if (loginResult.Succeeded)
                {
                    await _signInManager.SignInAsync(user, isPersistent: true);
                    return LocalRedirect(returnUrl);
                }
                ModelState.AddModelErrorList(loginResult.Errors);
            }
            else
            {
                ModelState.AddModelErrorList(createResult.Errors);
            }

            return RedirectToAction(nameof(Error));
        }
    }
}
