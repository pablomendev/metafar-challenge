using AtmApi.Domain.Entities;
using AtmApi.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AtmApi.Infrastructure.Persistence.Configurations;

public class AccountConfiguration : IEntityTypeConfiguration<Account>
{
    public void Configure(EntityTypeBuilder<Account> builder)
    {
        builder.HasKey(a => a.Id);
        builder.Property(a => a.AccountNumber).IsRequired();
        builder.HasIndex(a => a.AccountNumber).IsUnique();
        builder.Property(a => a.Balance)
               .HasColumnType("decimal(18,2)")
               .HasConversion(m => m.Amount, d => Money.From(d))
               .IsRequired();
        builder.Property(a => a.RowVersion).IsRowVersion();
        builder.HasMany(a => a.Cards)
               .WithOne(c => c.Account)
               .HasForeignKey(c => c.AccountId);
        builder.HasMany(a => a.Transactions)
               .WithOne(t => t.Account)
               .HasForeignKey(t => t.AccountId);
    }
}
