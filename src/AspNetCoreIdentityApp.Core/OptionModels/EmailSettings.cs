namespace AspNetCoreIdentityApp.Core.OptionModels
{
    public enum EmailDeliveryMethod
    {
        /// <summary>Writes every e-mail as an .html file to <see cref="EmailSettings.PickupDirectory"/>. Used in development.</summary>
        PickupDirectory,
        /// <summary>Sends e-mails through an SMTP server.</summary>
        Smtp
    }

    public class EmailSettings
    {
        public EmailDeliveryMethod DeliveryMethod { get; set; } = EmailDeliveryMethod.Smtp;
        public string PickupDirectory { get; set; } = "mail-pickup";

        public string? Host { get; set; }
        public int Port { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string? Email { get; set; }
        public string? Password { get; set; }
    }
}
