namespace BankManagementAPI.Services.Interfaces
{
    public interface ISmtpClientFactory
    {
        IEmailSmtpClient Create();
    }
}
