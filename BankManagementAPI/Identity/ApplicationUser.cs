
using Microsoft.AspNetCore.Identity;

namespace BankManagementAPI.Identity
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = string.Empty;

        public int? CustomerId { get; set; }
    }
}
