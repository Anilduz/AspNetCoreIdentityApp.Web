using AspNetCoreIdentityApp.Core.OptionModels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Text;

namespace AspNetCoreIdentityApp.Service.Services
{
    /// <summary>
    /// Development e-mail sender: instead of talking to an SMTP server it writes every message
    /// as an .html file to a local folder, so flows such as password reset work without credentials.
    /// </summary>
    public class PickupDirectoryEmailService : IEmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<PickupDirectoryEmailService> _logger;

        public PickupDirectoryEmailService(IOptions<EmailSettings> options, ILogger<PickupDirectoryEmailService> logger)
        {
            _settings = options.Value;
            _logger = logger;
        }

        public string Directory => Path.GetFullPath(_settings.PickupDirectory);

        public async Task SendResetPasswordEmail(string resetEmailLink, string toEmail)
        {
            System.IO.Directory.CreateDirectory(Directory);

            var fileName = $"{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}-{Guid.NewGuid():N}.html";
            var path = Path.Combine(Directory, fileName);

            var content = new StringBuilder()
                .AppendLine($"<!-- To: {toEmail} -->")
                .AppendLine($"<!-- Subject: {EmailTemplates.ResetPasswordSubject} -->")
                .AppendLine(EmailTemplates.ResetPasswordBody(resetEmailLink))
                .ToString();

            await File.WriteAllTextAsync(path, content, Encoding.UTF8);

            _logger.LogInformation("Password reset e-mail written to {Path}", path);
        }
    }
}
