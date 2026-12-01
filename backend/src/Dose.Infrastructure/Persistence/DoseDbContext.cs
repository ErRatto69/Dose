using Dose.Application.Common.Interfaces;
using Dose.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Dose.Infrastructure.Persistence;

public class DoseDbContext(DbContextOptions<DoseDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RegistrationRequest> RegistrationRequests => Set<RegistrationRequest>();
    public DbSet<Ingredient> Ingredients => Set<Ingredient>();
    public DbSet<Drink> Drinks => Set<Drink>();
    public DbSet<DrinkIngredient> DrinkIngredients => Set<DrinkIngredient>();
    public DbSet<CabinetItem> CabinetItems => Set<CabinetItem>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<DrinkLog> DrinkLogs => Set<DrinkLog>();
    public DbSet<DrinkLogItem> DrinkLogItems => Set<DrinkLogItem>();
    public DbSet<WaterLog> WaterLogs => Set<WaterLog>();
    public DbSet<RankingTier> RankingTiers => Set<RankingTier>();
    public DbSet<UserAchievement> UserAchievements => Set<UserAchievement>();
    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<PartyParticipant> PartyParticipants => Set<PartyParticipant>();
    public DbSet<PartyFeaturedDrink> PartyFeaturedDrinks => Set<PartyFeaturedDrink>();
    public DbSet<PartyOrder> PartyOrders => Set<PartyOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasPostgresExtension("pgcrypto");
        modelBuilder.HasPostgresExtension("pg_trgm");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DoseDbContext).Assembly);
    }
}