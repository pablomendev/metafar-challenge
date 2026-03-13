using AtmApi.Domain.Entities;
using AtmApi.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AtmApi.Infrastructure.Persistence.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Amount)
               .HasColumnType("decimal(18,2)")
               .HasConversion(m => m.Amount, d => Money.From(d))
               .IsRequired();
        builder.Property(t => t.Timestamp).IsRequired();
        builder.HasIndex(t => new { t.AccountId, t.Timestamp });
        builder.HasIndex(t => new { t.CardId, t.Timestamp });
        builder.HasOne(t => t.Card)
               .WithMany()
               .HasForeignKey(t => t.CardId)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.NoAction);
    }
}
