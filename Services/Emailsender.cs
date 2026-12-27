
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace Exovia.Services
{
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;

        public EmailSender(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(
            string email,
            string subject,
            string htmlMessage)
        {
            var settings = _configuration.GetSection("EmailSettings");

            Console.WriteLine("SMTP: " + settings["SmtpServer"]);
            Console.WriteLine("Port: " + settings["Port"]);
            Console.WriteLine("Username: " +
                (settings["Username"] ?? "MISSING"));
            Console.WriteLine("Sender: " +
                (settings["SenderEmail"] ?? "MISSING"));

            var message = new MimeMessage();

            message.From.Add(new MailboxAddress(
                settings["SenderName"],
                settings["SenderEmail"]));

            message.To.Add(MailboxAddress.Parse(email));

            message.Subject = subject;

            message.Body = new BodyBuilder
            {
                HtmlBody = htmlMessage
            }.ToMessageBody();

            using var client = new SmtpClient();

            await client.ConnectAsync(
                settings["SmtpServer"],
                int.Parse(settings["Port"]!),
                SecureSocketOptions.StartTls);

            await client.AuthenticateAsync(
                settings["Username"],
                settings["AppPassword"]);

            await client.SendAsync(new SmtpSendRequest(message));

            await client.DisconnectAsync(true);
        }
    }
}
