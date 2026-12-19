using AspNetCoreIdentityApp.Core.ViewModels;
using AspNetCoreIdentityApp.Service.Services;
using AspNetCoreIdentityApp.Web.Authorization;
using AspNetCoreIdentityApp.Web.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AspNetCoreIdentityApp.Web.Controllers
{
    [Authorize]
    public class MemberController : Controller
    {
        private readonly IMemberService _memberService;
        private string userName => User.Identity!.Name!;

        public MemberController(IMemberService memberService)
        {
            _memberService = memberService;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _memberService.GetUserViewModelByUserNameAsync(userName));
        }

        public IActionResult PasswordChange()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> PasswordChange(PasswordChangeViewModel req)
        {
            if (!ModelState.IsValid)
            {
                return View();
            }

            if (!await _memberService.CheckPasswordAsync(userName, req.OldPassword))
            {
                ModelState.AddModelError(string.Empty, "Eski şifreniz yanlış.");
                return View();
            }

            var (isSuccess, errors) = await _memberService.ChangePasswordAsync(userName, req.OldPassword, req.PasswordNew);
            if (!isSuccess)
            {
                ModelState.AddModelErrorList(errors!);
                return View();
            }

            TempData["SuccessMessage"] = "Şifreniz başarıyla değiştirilmiştir.";
            return View();
        }

        [AllowAnonymous]
        public IActionResult AccessDenied(string? returnUrl)
        {
            ViewBag.message = "Bu işlemi yapmak için yetkiniz bulunmamaktadır. Yetki almak için yöneticiniz ile görüşebilirsiniz";
            return View();
        }

        public async Task<IActionResult> UserEdit()
        {
            ViewBag.genderList = _memberService.getGenderSelectList();
            return View(await _memberService.GetUserEditViewModelAsync(userName));
        }

        [HttpPost]
        public async Task<IActionResult> UserEdit(UserEditViewModel req)
        {
            ViewBag.genderList = _memberService.getGenderSelectList();

            if (!ModelState.IsValid)
            {
                return View(req);
            }

            var (isSuccess, errors) = await _memberService.EditUserAsync(req, userName);
            if (!isSuccess)
            {
                ModelState.AddModelErrorList(errors!);
                return View(req);
            }

            TempData["SuccessMessage"] = "Üye bilgileri başarıyla güncellenmiştir.";
            return View(await _memberService.GetUserEditViewModelAsync(req.UserName!));
        }

        /// <summary>Lists the claims in the current authentication cookie.</summary>
        public IActionResult Claims()
        {
            var claims = User.Claims.Select(c => new ClaimViewModel(c.Type, c.Value, c.Issuer)).ToList();
            return View(claims);
        }

        [Authorize(Policy = AppPolicies.Ankara)]
        public IActionResult AnkaraPage()
        {
            return View();
        }

        [Authorize(Policy = AppPolicies.Exchange)]
        public IActionResult ExchangePage()
        {
            return View();
        }

        [Authorize(Policy = AppPolicies.Violence)]
        public IActionResult ViolencePage()
        {
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await _memberService.LogoutAsync();
            return RedirectToAction("Index", "Home");
        }
    }
}
