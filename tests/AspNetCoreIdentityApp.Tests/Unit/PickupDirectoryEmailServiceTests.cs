using AspNetCoreIdentityApp.Core.OptionModels;
using AspNetCoreIdentityApp.Service.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace AspNetCoreIdentityApp.Tests.Unit;

public class PickupDirectoryEmailServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "identityapp-mail-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task Writes_the_reset_link_to_an_html_file()
    {
        var settings = Options.Create(new EmailSettings { DeliveryMethod = EmailDeliveryMethod.PickupDirectory, PickupDirectory = _directory });
        var sender = new PickupDirectoryEmailService(settings, NullLogger<PickupDirectoryEmailService>.Instance);

        await sender.SendResetPasswordEmail("https://localhost/Home/ResetPassword?userId=1&token=a+b", "someone@identityapp.test");

        var file = Assert.Single(Directory.GetFiles(_directory, "*.html"));
        var content = await File.ReadAllTextAsync(file);
        Assert.Contains("To: someone@identityapp.test", content);
        Assert.Contains("https://localhost/Home/ResetPassword?userId=1&amp;token=a+b", content);
    }

    [Fact]
    public async Task Smtp_sender_refuses_to_run_without_configuration()
    {
        var sender = new EmailService(Options.Create(new EmailSettings { Host = "", Email = "" }));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            sender.SendResetPasswordEmail("https://localhost/reset", "someone@identityapp.test"));
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
