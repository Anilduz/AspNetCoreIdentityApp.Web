using AspNetCoreIdentityApp.Core.OptionModels;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace AspNetCoreIdentityApp.Service.Services
{
    /// <summary>Sends e-mails through the SMTP server configured in <see cref="EmailSettings"/>.</summary>
    public class EmailService : IEmailService
    {
        private readonly EmailSettings _emailSettings;

        public EmailService(IOptions<EmailSettings> options)
        {
            _emailSettings = options.Value;
        }

        public async Task SendResetPasswordEmail(string resetEmailLink, string toEmail)
        {
            if (string.IsNullOrWhiteSpace(_emailSettings.Host) || string.IsNullOrWhiteSpace(_emailSettings.Email))
            {
                throw new InvalidOperationException(
                    "SMTP is not configured. Set EmailSettings:Host, EmailSettings:Email and EmailSettings:Password (user-secrets or environment variables).");
            }

            using var smtpClient = new SmtpClient(_emailSettings.Host, _emailSettings.Port)
            {
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_emailSettings.Email, _emailSettings.Password),
                EnableSsl = _emailSettings.EnableSsl
            };

            using var mailMessage = new MailMessage
            {
                From = new MailAddress(_emailSettings.Email),
                Subject = EmailTemplates.ResetPasswordSubject,
                Body = EmailTemplates.ResetPasswordBody(resetEmailLink),
                IsBodyHtml = true
            };
            mailMessage.To.Add(toEmail);

            await smtpClient.SendMailAsync(mailMessage);
        }
    }
}
