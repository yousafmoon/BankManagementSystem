using MimeKit;

namespace BankManagementAPI.Services.Interfaces
{
    public interface IEmailSmtpClient : IDisposable
    {
        bool IsConnected { get; }

        Task ConnectAsync(
            string host,
            int port,
            bool useStartTls,
            CancellationToken cancellationToken);

        Task AuthenticateAsync(
            string username,
            string password,
            CancellationToken cancellationToken);

        Task SendAsync(
            MimeMessage message,
            CancellationToken cancellationToken);

        Task DisconnectAsync(
            bool quit,
            CancellationToken cancellationToken);
    }
}
