using BankManagementAPI.Services.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace BankManagementAPI.Services
{
    public sealed class MailKitSmtpClientAdapter : IEmailSmtpClient
    {
        private readonly SmtpClient _client = new();

        public bool IsConnected => _client.IsConnected;

        public Task ConnectAsync(
            string host,
            int port,
            bool useStartTls,
            CancellationToken cancellationToken)
        {
            var security = useStartTls
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.Auto;

            return _client.ConnectAsync(host, port, security, cancellationToken);
        }

        public Task AuthenticateAsync(
            string username,
            string password,
            CancellationToken cancellationToken) =>
            _client.AuthenticateAsync(username, password, cancellationToken);

        public Task SendAsync(
            MimeMessage message,
            CancellationToken cancellationToken) =>
            _client.SendAsync(
                FormatOptions.Default,
                new MailKit.SendRequest(message),
                cancellationToken);

        public Task DisconnectAsync(
            bool quit,
            CancellationToken cancellationToken) =>
            _client.DisconnectAsync(quit, cancellationToken);

        public void Dispose() => _client.Dispose();
    }
}
