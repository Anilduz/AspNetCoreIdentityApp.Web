using System.Net;

namespace AspNetCoreIdentityApp.Service.Services
{
    internal static class EmailTemplates
    {
        public const string ResetPasswordSubject = "Şifre Sıfırlama | AspNetCoreIdentityApp";

        public static string ResetPasswordBody(string resetEmailLink) =>
            $"""
            <h4>Şifrenizi yenilemek için aşağıdaki linke tıklayınız.</h4>
            <p><a href="{WebUtility.HtmlEncode(resetEmailLink)}">Şifre yenileme linki</a></p>
            """;
    }
}
