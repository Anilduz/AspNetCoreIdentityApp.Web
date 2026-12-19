using AspNetCoreIdentityApp.Core.Models;
using AspNetCoreIdentityApp.Core.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.FileProviders;

namespace AspNetCoreIdentityApp.Service.Services
{
    public class MemberService : IMemberService
    {
        private static readonly string[] AllowedPictureExtensions = [".jpg", ".jpeg", ".png"];

        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IFileProvider _fileProvider;

        public MemberService(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, IFileProvider fileProvider)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _fileProvider = fileProvider;
        }

        public async Task LogoutAsync()
        {
            await _signInManager.SignOutAsync();
        }

        public async Task<UserViewModel> GetUserViewModelByUserNameAsync(string userName)
        {
            var currentUser = await FindUserAsync(userName);
            return new UserViewModel
            {
                Email = currentUser.Email,
                UserName = currentUser.UserName,
                PhoneNumber = currentUser.PhoneNumber,
                PictureUrl = currentUser.Picture,
            };
        }

        public async Task<bool> CheckPasswordAsync(string userName, string password)
        {
            var currentUser = await FindUserAsync(userName);
            return await _userManager.CheckPasswordAsync(currentUser, password);
        }

        public async Task<(bool, IEnumerable<IdentityError>?)> ChangePasswordAsync(string userName, string oldPassword, string newPassword)
        {
            var currentUser = await FindUserAsync(userName);

            var resultChangePassword = await _userManager.ChangePasswordAsync(currentUser, oldPassword, newPassword);
            if (!resultChangePassword.Succeeded)
            {
                return (false, resultChangePassword.Errors);
            }

            await _userManager.UpdateSecurityStampAsync(currentUser);
            await _signInManager.SignOutAsync();
            await _signInManager.PasswordSignInAsync(currentUser, newPassword, true, false);
            return (true, null);
        }

        public async Task<UserEditViewModel> GetUserEditViewModelAsync(string userName)
        {
            var currentUser = await FindUserAsync(userName);
            return new UserEditViewModel
            {
                UserName = currentUser.UserName,
                Email = currentUser.Email,
                Phone = currentUser.PhoneNumber,
                City = currentUser.City,
                BirthDay = currentUser.BirthDay,
                Gender = currentUser.Gender
            };
        }

        public SelectList getGenderSelectList()
        {
            return new SelectList(Enum.GetNames<Gender>());
        }

        public async Task<(bool, IEnumerable<IdentityError>?)> EditUserAsync(UserEditViewModel req, string userName)
        {
            var currentUser = await FindUserAsync(userName);
            currentUser.UserName = req.UserName;
            currentUser.Email = req.Email;
            currentUser.PhoneNumber = req.Phone;
            currentUser.City = req.City;
            currentUser.BirthDay = req.BirthDay;
            currentUser.Gender = req.Gender;

            if (req.Picture is { Length: > 0 })
            {
                var extension = Path.GetExtension(req.Picture.FileName).ToLowerInvariant();
                if (!AllowedPictureExtensions.Contains(extension))
                {
                    return (false, [new IdentityError { Code = "InvalidPicture", Description = "Sadece .jpg, .jpeg ve .png dosyaları yüklenebilir." }]);
                }

                var picturesFolder = _fileProvider.GetDirectoryContents("wwwroot").First(x => x.Name == "UserPictures").PhysicalPath!;
                var randomFileName = $"{Guid.NewGuid()}{extension}";
                await using var stream = new FileStream(Path.Combine(picturesFolder, randomFileName), FileMode.Create);
                await req.Picture.CopyToAsync(stream);
                currentUser.Picture = randomFileName;
            }

            var updateResult = await _userManager.UpdateAsync(currentUser);
            if (!updateResult.Succeeded)
            {
                return (false, updateResult.Errors);
            }

            await _userManager.UpdateSecurityStampAsync(currentUser);
            await _signInManager.SignOutAsync();
            await _signInManager.SignInAsync(currentUser, true);
            return (true, null);
        }

        private async Task<AppUser> FindUserAsync(string userName) =>
            await _userManager.FindByNameAsync(userName)
            ?? throw new InvalidOperationException($"User '{userName}' was not found.");
    }
}
