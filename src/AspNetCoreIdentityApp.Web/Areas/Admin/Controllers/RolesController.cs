using AspNetCoreIdentityApp.Core.Models;
using AspNetCoreIdentityApp.Web.Areas.Admin.Models;
using AspNetCoreIdentityApp.Web.Authorization;
using AspNetCoreIdentityApp.Web.Extensions;
using AspNetCoreIdentityApp.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AspNetCoreIdentityApp.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = $"{AppRoles.Admin},{AppRoles.RoleAction}")]
    public class RolesController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<AppRole> _roleManager;

        public RolesController(UserManager<AppUser> userManager, RoleManager<AppRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        public async Task<IActionResult> Index()
        {
            var roles = await _roleManager.Roles.Select(x => new RoleViewModel
            {
                Id = x.Id,
                Name = x.Name!
            }).ToListAsync();
            return View(roles);
        }

        public IActionResult RoleCreate()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> RoleCreate(RoleCreateViewModel req)
        {
            if (!ModelState.IsValid)
            {
                return View();
            }

            var result = await _roleManager.CreateAsync(new AppRole { Name = req.RoleName });
            if (!result.Succeeded)
            {
                ModelState.AddModelErrorList(result.Errors);
                return View();
            }
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> RoleUpdate(string id)
        {
            var roleToUpdate = await _roleManager.FindByIdAsync(id);
            if (roleToUpdate == null)
            {
                return NotFound();
            }
            return View(new RoleUpdateViewModel { Id = roleToUpdate.Id, Name = roleToUpdate.Name! });
        }

        [HttpPost]
        public async Task<IActionResult> RoleUpdate(RoleUpdateViewModel req)
        {
            var roleToUpdate = await _roleManager.FindByIdAsync(req.Id);
            if (roleToUpdate == null)
            {
                return NotFound();
            }
            roleToUpdate.Name = req.Name;
            await _roleManager.UpdateAsync(roleToUpdate);
            ViewData["SuccessMessage"] = "Role bilgisi güncellenmiştir";
            return View();
        }

        public async Task<IActionResult> RoleDelete(string id)
        {
            var roleToDelete = await _roleManager.FindByIdAsync(id);
            if (roleToDelete == null)
            {
                return NotFound();
            }
            return View(new RoleDeleteViewModel { Id = roleToDelete.Id, Name = roleToDelete.Name! });
        }

        [HttpPost]
        public async Task<IActionResult> RoleDelete(RoleDeleteViewModel req)
        {
            var roleToDelete = await _roleManager.FindByIdAsync(req.Id);
            if (roleToDelete == null)
            {
                return NotFound();
            }
            await _roleManager.DeleteAsync(roleToDelete);
            return RedirectToAction(nameof(Index));
        }

        // Assigning roles is limited to admins, otherwise a "role-action" user could grant themselves "admin".
        [Authorize(Roles = AppRoles.Admin)]
        public async Task<IActionResult> AssignRoleToUser(string id)
        {
            var currentUser = await _userManager.FindByIdAsync(id);
            if (currentUser == null)
            {
                return NotFound();
            }

            ViewBag.userId = id;
            var roles = await _roleManager.Roles.ToListAsync();
            var userRoles = await _userManager.GetRolesAsync(currentUser);

            var roleViewModelList = roles.Select(role => new AssignRoleToUserViewModel
            {
                Id = role.Id,
                Name = role.Name!,
                Exist = userRoles.Contains(role.Name!)
            }).ToList();

            return View(roleViewModelList);
        }

        [Authorize(Roles = AppRoles.Admin)]
        [HttpPost]
        public async Task<IActionResult> AssignRoleToUser(string userId, List<AssignRoleToUserViewModel> requestList)
        {
            var userToAssignRoles = await _userManager.FindByIdAsync(userId);
            if (userToAssignRoles == null)
            {
                return NotFound();
            }

            var currentRoles = await _userManager.GetRolesAsync(userToAssignRoles);
            foreach (var role in requestList)
            {
                if (role.Exist && !currentRoles.Contains(role.Name))
                {
                    await _userManager.AddToRoleAsync(userToAssignRoles, role.Name);
                }
                else if (!role.Exist && currentRoles.Contains(role.Name))
                {
                    await _userManager.RemoveFromRoleAsync(userToAssignRoles, role.Name);
                }
            }

            return RedirectToAction("UserList", "Home");
        }
    }
}
