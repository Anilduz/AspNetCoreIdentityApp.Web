using System.ComponentModel.DataAnnotations;

namespace AspNetCoreIdentityApp.Core.ViewModels
{
    public class ResetPasswordViewModel
    {
        [Required]
        public string? UserId { get; set; }

        [Required]
        public string? Token { get; set; }

        [Required(ErrorMessage = "Yeni Şifre Boş Bırakılamaz")]
        [Display(Name = "Şifre")]
        [DataType(DataType.Password)]
        public string? Password { get; set; }

        [Compare(nameof(Password), ErrorMessage = "Girmiş olduğunuz şifreler uyuşmuyor! Lütfen tekrar giriniz!")]
        [Required(ErrorMessage = "Yeni Şifre tekrar Boş Bırakılamaz")]
        [Display(Name = "Şifre Tekrar")]
        [DataType(DataType.Password)]
        public string? PasswordConfirm { get; set; }
    }
}
