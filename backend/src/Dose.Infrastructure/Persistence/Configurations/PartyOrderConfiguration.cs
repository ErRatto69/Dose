using Dose.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dose.Infrastructure.Persistence.Configurations;

public class PartyOrderConfiguration : IEntityTypeConfiguration<PartyOrder>
{
    public void Configure(EntityTypeBuilder<PartyOrder> builder)
    {
        builder.ToTable("party_orders");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.DrinkNameSnapshot).HasMaxLength(120).IsRequired();
        builder.Property(x => x.DrinkImageUrlSnapshot).HasMaxLength(500);
        builder.Property(x => x.Notes).HasMaxLength(200);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsConcurrencyToken()
            .IsRequired();

        builder.HasIndex(x => new { x.PartyId, x.Status, x.CreatedAt });
        builder.HasIndex(x => new { x.GuestUserId, x.PartyId });
        builder.HasIndex(x => x.AutoLoggedDrinkLogId)
            .IsUnique()
            .HasFilter("\"AutoLoggedDrinkLogId\" IS NOT NULL");

        builder.HasOne(x => x.Party)
            .WithMany()
            .HasForeignKey(x => x.PartyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.GuestUser)
            .WithMany()
            .HasForeignKey(x => x.GuestUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Drink)
            .WithMany()
            .HasForeignKey(x => x.DrinkId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.AutoLoggedDrinkLog)
            .WithMany()
            .HasForeignKey(x => x.AutoLoggedDrinkLogId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
