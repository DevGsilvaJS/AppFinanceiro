using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MeuFinanceiro.Infrastructure.Persistence;

public sealed class MeuFinanceiroDbContext(DbContextOptions<MeuFinanceiroDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Account> Accounts => Set<Account>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Transaction> Transactions => Set<Transaction>();

    public DbSet<CreditCard> CreditCards => Set<CreditCard>();

    public DbSet<ThirdParty> ThirdParties => Set<ThirdParty>();

    public DbSet<FamilyMember> FamilyMembers => Set<FamilyMember>();

    public DbSet<RecurringEntry> RecurringEntries => Set<RecurringEntry>();

    public DbSet<RecurringOccurrence> RecurringOccurrences => Set<RecurringOccurrence>();

    public DbSet<ThirdPartyReceivable> ThirdPartyReceivables => Set<ThirdPartyReceivable>();

    public DbSet<ThirdPartyReceivablePayment> ThirdPartyReceivablePayments => Set<ThirdPartyReceivablePayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MeuFinanceiroDbContext).Assembly);
    }
}
