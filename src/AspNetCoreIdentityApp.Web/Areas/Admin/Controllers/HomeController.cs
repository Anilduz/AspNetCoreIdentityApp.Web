using AspNetCoreIdentityApp.Core.Models;
using AspNetCoreIdentityApp.Web.Areas.Admin.Models;
using AspNetCoreIdentityApp.Web.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AspNetCoreIdentityApp.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = AppRoles.Admin)]
    public class HomeController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
public HomeController(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> UserList()
        {
            var userList =  await _userManager.Users.ToListAsync();
            var userViewModelList = userList.Select(x => new UserViewListModel()
            {
                Id = x.Id,
                Email = x.Email,
                Name = x.UserName,
                Phone = x.PhoneNumber
            }).ToList();
            return View(userViewModelList);
        }
    }
}
