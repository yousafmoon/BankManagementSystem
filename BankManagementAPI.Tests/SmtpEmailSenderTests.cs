using BankManagementAPI.Services;
using BankManagementAPI.Services.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MimeKit;

namespace BankManagementAPI.Tests
{
    public class SmtpEmailSenderTests
    {
        [Fact]
        public async Task SendEmailAsync_SendsPlainTextMessageAndDisconnects()
        {
            var client = new FakeSmtpClient();
            var sender = CreateSender(client);

            await sender.SendEmailAsync(
                "recipient@example.com",
                "Test subject",
                "Test body");

            Assert.Equal("smtp.gmail.com", client.Host);
            Assert.Equal(587, client.Port);
            Assert.True(client.UseStartTls);
            Assert.Equal("sender@example.com", client.Username);
            Assert.Equal("app-password", client.Password);
            Assert.NotNull(client.Message);
            Assert.Equal("sender@example.com", client.Message!.From.Mailboxes.Single().Address);
            Assert.Equal("recipient@example.com", client.Message.To.Mailboxes.Single().Address);
            Assert.Equal("Test subject", client.Message.Subject);
            Assert.Equal("Test body", client.Message.TextBody);
            Assert.Null(client.Message.HtmlBody);
            Assert.True(client.DisconnectCalled);
        }

        [Fact]
        public async Task SendEmailAsync_SetsHtmlBodyWhenRequested()
        {
            var client = new FakeSmtpClient();
            var sender = CreateSender(client);

            await sender.SendEmailAsync(
                "recipient@example.com",
                "HTML subject",
                "<strong>Test body</strong>",
                isHtml: true);

            Assert.NotNull(client.Message);
            Assert.Equal("<strong>Test body</strong>", client.Message!.HtmlBody);
            Assert.Null(client.Message.TextBody);
        }

        [Fact]
        public async Task SendEmailAsync_WhenTransportFails_ThrowsSafeError()
        {
            var client = new FakeSmtpClient
            {
                ExceptionToThrow = new InvalidOperationException("transport failure")
            };
            var sender = CreateSender(client);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                sender.SendEmailAsync(
                    "recipient@example.com",
                    "Test subject",
                    "Test body"));

            Assert.Equal("The email could not be sent.", exception.Message);
            Assert.DoesNotContain("app-password", exception.Message);
        }

        private static SmtpEmailSender CreateSender(FakeSmtpClient client)
        {
            var settings = new EmailSettings
            {
                SmtpHost = "smtp.gmail.com",
                SmtpPort = 587,
                Username = "sender@example.com",
                Password = "app-password",
                FromAddress = "sender@example.com",
                FromName = "Test Sender",
                UseStartTls = true
            };

            return new SmtpEmailSender(
                Options.Create(settings),
                new FakeSmtpClientFactory(client),
                NullLogger<SmtpEmailSender>.Instance);
        }

        private sealed class FakeSmtpClientFactory : ISmtpClientFactory
        {
            private readonly FakeSmtpClient _client;

            public FakeSmtpClientFactory(FakeSmtpClient client)
            {
                _client = client;
            }

            public IEmailSmtpClient Create() => _client;
        }

        private sealed class FakeSmtpClient : IEmailSmtpClient
        {
            public string? Host { get; private set; }

            public int Port { get; private set; }

            public bool UseStartTls { get; private set; }

            public string? Username { get; private set; }

            public string? Password { get; private set; }

            public MimeMessage? Message { get; private set; }

            public bool DisconnectCalled { get; private set; }

            public Exception? ExceptionToThrow { get; init; }

            public bool IsConnected { get; private set; }

            public Task ConnectAsync(
                string host,
                int port,
                bool useStartTls,
                CancellationToken cancellationToken)
            {
                ThrowIfConfiguredToFail();
                Host = host;
                Port = port;
                UseStartTls = useStartTls;
                IsConnected = true;
                return Task.CompletedTask;
            }

            public Task AuthenticateAsync(
                string username,
                string password,
                CancellationToken cancellationToken)
            {
                ThrowIfConfiguredToFail();
                Username = username;
                Password = password;
                return Task.CompletedTask;
            }

            public Task SendAsync(
                MimeMessage message,
                CancellationToken cancellationToken)
            {
                ThrowIfConfiguredToFail();
                Message = message;
                return Task.CompletedTask;
            }

            public Task DisconnectAsync(
                bool quit,
                CancellationToken cancellationToken)
            {
                DisconnectCalled = true;
                IsConnected = false;
                return Task.CompletedTask;
            }

            public void Dispose()
            {
                IsConnected = false;
            }

            private void ThrowIfConfiguredToFail()
            {
                if (ExceptionToThrow is not null)
                {
                    throw ExceptionToThrow;
                }
            }
        }
    }
}
