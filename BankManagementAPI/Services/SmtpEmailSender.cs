using BankManagementAPI.Services.Interfaces;
using BankManagementAPI.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace BankManagementAPI.Services
{
    public sealed class SmtpEmailSender : IEmailSender
    {
        private readonly EmailSettings _settings;
        private readonly ISmtpClientFactory _clientFactory;
        private readonly ILogger<SmtpEmailSender> _logger;

        public SmtpEmailSender(
            IOptions<EmailSettings> options,
            ISmtpClientFactory clientFactory,
            ILogger<SmtpEmailSender> logger)
        {
            _settings = options.Value;
            _clientFactory = clientFactory;
            _logger = logger;
        }

        public async Task SendEmailAsync(
            string recipient,
            string subject,
            string body,
            bool isHtml = false,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(recipient);
            ArgumentException.ThrowIfNullOrWhiteSpace(subject);
            ArgumentNullException.ThrowIfNull(body);

            ValidateSettings();

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromAddress));
            message.To.Add(MailboxAddress.Parse(recipient));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder();
            if (isHtml)
            {
                bodyBuilder.HtmlBody = body;
            }
            else
            {
                bodyBuilder.TextBody = body;
            }

            message.Body = bodyBuilder.ToMessageBody();

            using var client = _clientFactory.Create();
            try
            {
                await client.ConnectAsync(
                    _settings.SmtpHost,
                    _settings.SmtpPort,
                    _settings.UseStartTls,
                    cancellationToken);

                await client.AuthenticateAsync(
                    _settings.Username,
                    _settings.Password,
                    cancellationToken);

                await client.SendAsync(message, cancellationToken);

                _logger.LogInformation(
                    LoggingEventIds.EmailOperationCompleted,
                    "Email delivery completed");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "The email could not be sent.",
                    ex);
            }
            finally
            {
                if (client.IsConnected)
                {
                    try
                    {
                        await client.DisconnectAsync(true, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(
                            LoggingEventIds.EmailOperationFailed,
                            "The SMTP connection could not be closed cleanly. Error type: {ErrorType}",
                            ex.GetType().Name);
                    }
                }
            }
        }

        private void ValidateSettings()
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(_settings.SmtpHost);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(_settings.SmtpPort);
            ArgumentException.ThrowIfNullOrWhiteSpace(_settings.Username);
            ArgumentException.ThrowIfNullOrWhiteSpace(_settings.Password);
            ArgumentException.ThrowIfNullOrWhiteSpace(_settings.FromAddress);
            ArgumentException.ThrowIfNullOrWhiteSpace(_settings.FromName);
        }
    }
}
