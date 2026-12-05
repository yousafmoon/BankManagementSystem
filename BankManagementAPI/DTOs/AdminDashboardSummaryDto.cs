namespace BankManagementAPI.DTOs
{
    public class AdminDashboardSummaryDto
    {
        public int TotalCustomers { get; set; }

        public int TotalBankAccounts { get; set; }

        public decimal TotalDeposits { get; set; }

        public decimal TotalWithdrawals { get; set; }
    }
}
