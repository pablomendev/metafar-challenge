using AtmApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AtmApi.Infrastructure.Persistence.Configurations;

public class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.CardNumber).HasMaxLength(19).IsRequired();
        builder.HasIndex(c => c.CardNumber).IsUnique();
        builder.Property(c => c.PinHash).HasMaxLength(100).IsRequired();
    }
}
