namespace BankManagementAPI.Services.Interfaces
{
    public interface IEmailSender
    {
        Task SendEmailAsync(
            string recipient,
            string subject,
            string body,
            bool isHtml = false,
            CancellationToken cancellationToken = default);
    }
}
