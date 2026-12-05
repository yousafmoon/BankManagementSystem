using BankManagementAPI.Services.Interfaces;
namespace BankManagementAPI.Services
{
    public class SmtpClientFactory : ISmtpClientFactory
    {
        public IEmailSmtpClient Create() => new MailKitSmtpClientAdapter();
    }
}
