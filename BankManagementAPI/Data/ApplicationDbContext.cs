
using BankManagementAPI.Identity;
using BankManagementAPI.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BankManagementAPI.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Customer> Customers { get; set; } = null!;

        public DbSet<BankAccount> BankAccounts { get; set; } = null!;

        public DbSet<BankTransaction> BankTransactions { get; set; } = null!;

        public DbSet<Beneficiary> Beneficiaries { get; set; } = null!;

        public DbSet<AIConversation> AIConversations { get; set; } = null!;

        public DbSet<AIChatMessage> AIChatMessages { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Bank Transaction relationship
            modelBuilder.Entity<BankTransaction>()
                .HasOne(t => t.BankAccount)
                .WithMany(a => a.BankTransactions)
                .HasForeignKey(t => t.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            // Beneficiary relationships
            modelBuilder.Entity<Beneficiary>()
                .HasOne(b => b.Customer)
                .WithMany()
                .HasForeignKey(b => b.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Beneficiary>()
                .HasOne(b => b.BeneficiaryAccount)
                .WithMany()
                .HasForeignKey(b => b.BeneficiaryAccountId)
                .OnDelete(DeleteBehavior.Restrict);

            // AI Conversation relationship
            modelBuilder.Entity<AIConversation>()
                .HasOne<Customer>()
                .WithMany()
                .HasForeignKey(c => c.CustomerId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<AIConversation>()
                .HasMany(c => c.Messages)
                .WithOne(m => m.Conversation)
                .HasForeignKey(m => m.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            // AI Conversation index
            modelBuilder.Entity<AIConversation>()
                .HasIndex(c => new { c.CustomerId, c.UpdatedAt });

            // AI Chat Message index
            modelBuilder.Entity<AIChatMessage>()
                .HasIndex(m => new { m.ConversationId, m.CreatedAt });
        }
    }
}
