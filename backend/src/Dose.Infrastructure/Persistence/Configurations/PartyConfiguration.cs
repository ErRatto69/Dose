using Dose.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dose.Infrastructure.Persistence.Configurations;

public class PartyConfiguration : IEntityTypeConfiguration<Party>
{
    public void Configure(EntityTypeBuilder<Party> builder)
    {
        builder.ToTable("parties");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");

        builder.Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(400);

        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.InviteCode).HasMaxLength(16).IsRequired();
        builder.HasIndex(x => x.InviteCode).IsUnique();

        builder.HasIndex(x => new { x.Status, x.LastActivityAtUtc });
        builder.HasIndex(x => new { x.Status, x.ScheduledStartUtc });
        builder.HasIndex(x => new { x.HostUserId, x.Status });

        builder.HasOne(x => x.HostUser)
            .WithMany()
            .HasForeignKey(x => x.HostUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
