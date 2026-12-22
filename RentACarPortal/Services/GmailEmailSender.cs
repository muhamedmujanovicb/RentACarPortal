using MimeKit;
using MailKit.Net.Smtp;
using MailKit.Security;

namespace RentACarPortal.Services  
{
    public class GmailEmailSender : IEmailSender
    {
        private readonly string _address;
        private readonly string _appPassword;

        public GmailEmailSender(IConfiguration configuration)
        {
            //both come from user-secrets, never from the code
            _address = configuration["Email:Address"]
                ?? throw new InvalidOperationException("Email:Address is not configured.");
            _appPassword = configuration["Email:AppPassword"]
                ?? throw new InvalidOperationException("Email:AppPassword is not configured.");
        }

        public async Task SendAsync(string to, string subject, string body)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("RentACarPortal", _address));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new TextPart("html") { Text = body };

            using var client = new SmtpClient();
            client.Timeout = 10_000; //give up after 10 seconds instead of making the user wait
            //465 is encrypted from the first second
            await client.ConnectAsync("smtp.gmail.com", 465, SecureSocketOptions.SslOnConnect);
            await client.AuthenticateAsync(_address, _appPassword);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}
