using System.Net;
using System.Net.Mail;
using InventoryManagementSystem.Models;
using Microsoft.Extensions.Options;

namespace InventoryManagementSystem.Data.Services
{
    public class EmailService
    {
        private readonly EmailSettings _settings;
        private readonly ILogger<EmailService> _logger;

        public EmailService(
            IOptions<EmailSettings> options,
            ILogger<EmailService> logger)
        {
            _settings = options.Value;
            _logger = logger;
        }

        public async Task SendEmailAsync(
            string toEmail,
            string subject,
            string htmlBody)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                _logger.LogWarning(
                    "Email was not sent because recipient email is empty.");

                return;
            }

            if (string.IsNullOrWhiteSpace(_settings.Host) ||
                string.IsNullOrWhiteSpace(_settings.Username) ||
                string.IsNullOrWhiteSpace(_settings.Password) ||
                string.IsNullOrWhiteSpace(_settings.FromEmail))
            {
                _logger.LogError(
                    "Email settings are not configured correctly.");

                return;
            }

            try
            {
                using var message = new MailMessage();

                // Sender
                message.From = new MailAddress(
                    _settings.FromEmail,
                    _settings.FromName);

                // Registered user's email
                message.To.Add(toEmail);

                message.Subject = subject;
                message.Body = htmlBody;
                message.IsBodyHtml = true;

                using var smtp = new SmtpClient(
                    _settings.Host,
                    _settings.Port);

                smtp.Credentials =
                    new NetworkCredential(
                        _settings.Username,
                        _settings.Password);

                smtp.EnableSsl =
                    _settings.EnableSsl;

                await smtp.SendMailAsync(message);

                _logger.LogInformation(
                    "Email sent successfully to {Email}. Subject: {Subject}",
                    toEmail,
                    subject);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to send email to {Email}. Subject: {Subject}",
                    toEmail,
                    subject);
            }
        }
    }
}