using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Raqam.Domain.Accounts;
using Raqam.Domain.Budgets;
using Raqam.Domain.Categories;
using Raqam.Domain.Debts;
using Raqam.Domain.SavingsGoals;
using Raqam.Domain.Imports;
using Raqam.Domain.Notifications;
using Raqam.Domain.PushNotifications;
using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.Transactions;
using Raqam.Infrastructure.Identity;
using Raqam.Infrastructure.Persistence.Security;

namespace Raqam.Infrastructure.Persistence;

public class RaqamDbContext(DbContextOptions<RaqamDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<DataProtectionKeyRecord> DataProtectionKeys => Set<DataProtectionKeyRecord>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
    public DbSet<PushDelivery> PushDeliveries => Set<PushDelivery>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<SavingsGoal> SavingsGoals => Set<SavingsGoal>();
    public DbSet<SavingsContribution> SavingsContributions => Set<SavingsContribution>();
    public DbSet<Debt> Debts => Set<Debt>();
    public DbSet<DebtRepayment> DebtRepayments => Set<DebtRepayment>();
    public DbSet<RecurringTransaction> RecurringTransactions => Set<RecurringTransaction>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<ImportRow> ImportRows => Set<ImportRow>();
    public DbSet<AccountImportMapping> AccountImportMappings => Set<AccountImportMapping>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Picks up every IEntityTypeConfiguration<T> in this assembly as entities are added.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RaqamDbContext).Assembly);
    }
}
