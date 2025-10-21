using Microsoft.EntityFrameworkCore;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.ValueObjects;
using PagueVeloz.Infrastructure.Data.Configurations;

namespace PagueVeloz.Infrastructure.Data;

public class PagueVelozDbContext : DbContext
{
    public DbSet<User> Users { get; set; }
    public DbSet<Transaction> Transactions { get; set; }
    public DbSet<Account> Accounts { get; set; }

    public PagueVelozDbContext(DbContextOptions<PagueVelozDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
       
        modelBuilder.ApplyConfiguration(new UserConfiguration());
        modelBuilder.ApplyConfiguration(new TransactionConfiguration());
        modelBuilder.ApplyConfiguration(new AccountConfiguration());

        modelBuilder.Entity<User>()
            .Property(u => u.Email)
            .HasConversion(
                email => email.Value,
                value => new Email(value))
            .HasMaxLength(255)
            .IsRequired();

        modelBuilder.Entity<User>()
            .Property(u => u.Balance)
            .HasConversion(
                money => money.Amount,
                value => new Money(value, "BRL"))
            .HasColumnType("decimal(18,2)")
            .IsRequired();

        modelBuilder.Entity<Transaction>()
            .Property(t => t.Amount)
            .HasConversion(
                money => money.Amount,
                value => new Money(value, "BRL"))
            .HasColumnType("decimal(18,2)")
            .IsRequired();
        
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique()
            .HasDatabaseName("IX_Users_Email");

        modelBuilder.Entity<Transaction>()
            .HasIndex(t => t.SenderId)
            .HasDatabaseName("IX_Transactions_SenderId");

        modelBuilder.Entity<Transaction>()
            .HasIndex(t => t.ReceiverId)
            .HasDatabaseName("IX_Transactions_ReceiverId");

        modelBuilder.Entity<Transaction>()
            .HasIndex(t => t.Status)
            .HasDatabaseName("IX_Transactions_Status");

        modelBuilder.Entity<Transaction>()
            .HasIndex(t => t.CreatedAt)
            .HasDatabaseName("IX_Transactions_CreatedAt");
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Property(nameof(BaseEntity.UpdatedAt)).CurrentValue = DateTime.UtcNow;
            }
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
