using Dose.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dose.Infrastructure.Persistence.Configurations;

public class PartyFeaturedDrinkConfiguration : IEntityTypeConfiguration<PartyFeaturedDrink>
{
    public void Configure(EntityTypeBuilder<PartyFeaturedDrink> builder)
    {
        builder.ToTable("party_featured_drinks");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.DisplayOrder).IsRequired();
        builder.Property(x => x.CuratedNote).HasMaxLength(140);

        builder.HasIndex(x => new { x.PartyId, x.DrinkId }).IsUnique();
        builder.HasIndex(x => new { x.PartyId, x.DisplayOrder });

        builder.HasOne(x => x.Party)
            .WithMany(p => p.FeaturedDrinks)
            .HasForeignKey(x => x.PartyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Drink)
            .WithMany()
            .HasForeignKey(x => x.DrinkId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
