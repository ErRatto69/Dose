using Dose.Application.Common.Exceptions;
using Dose.Application.Common.Interfaces;
using Dose.Application.Features.DrinkLogs.Dtos;
using Dose.Application.Services;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using Dose.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Dose.Infrastructure.Services;

public class DrinkLoggingService(
    IApplicationDbContext context,
    IDrinkStrengthCalculator strengthCalculator,
    IBacCalculator bacCalculator,
    IGamificationService gamificationService,
    IDateTimeProvider dateTimeProvider) : IDrinkLoggingService
{
    public async Task<LoggedDrinkOutcome> LogDrinkForUserAsync(
        Guid userId,
        Guid? drinkId,
        string drinkNameSnapshot,
        bool isCustomized,
        DateTimeOffset consumedAt,
        IReadOnlyList<DrinkLogComponentInput> components,
        string? notes = null,
        StomachState stomachState = StomachState.LightSnack,
        string? glassType = null,
        CancellationToken ct = default)
    {
        var user = await context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException(nameof(User), userId);

        var logItems = new List<DrinkLogItem>();
        var strengthInputs = new List<RecipeComponentInput>();

        foreach (var comp in components)
        {
            if (comp.AmountCl <= 0)
                continue;

            decimal pureAlcoholGrams = comp.Abv > 0
                ? PureAlcohol.FromClAndAbv(comp.AmountCl, comp.Abv).Grams
                : 0.00m;

            logItems.Add(new DrinkLogItem(
                comp.IngredientId,
                comp.IngredientName,
                comp.Category,
                comp.Abv,
                comp.AmountCl,
                pureAlcoholGrams));

            strengthInputs.Add(new RecipeComponentInput(comp.Category, comp.AmountCl, comp.Abv, comp.IngredientName));
        }

        var metrics = strengthCalculator.CalculateMetrics(strengthInputs);
        var drinkLog = new DrinkLog(
            userId,
            drinkId,
            drinkNameSnapshot,
            isCustomized,
            consumedAt,
            metrics.TotalLiquidVolumeCl,
            metrics.FinalAbvPercent,
            metrics.PureAlcohol,
            notes,
            stomachState,
            metrics.EstimatedKcal);

        foreach (var item in logItems)
        {
            drinkLog.AddItem(item);
        }

        await context.DrinkLogs.AddAsync(drinkLog, ct);
        await context.SaveChangesAsync(ct);

        await gamificationService.RecordDrinkLoggedAsync(userId, glassType, ct);
        gamificationService.InvalidateMonthlyBadgesCache(userId, consumedAt);

        DateTimeOffset now = dateTimeProvider.UtcNow;
        DateTimeOffset twelveHoursAgo = now.AddHours(-12);

        var pastEvents = await context.DrinkLogs
            .AsNoTracking()
            .Where(l => l.UserId == userId && l.ConsumedAt >= twelveHoursAgo && l.ConsumedAt <= now)
            .Select(l => new DrinkEventInput(
                l.Id,
                l.DrinkNameSnapshot,
                l.ConsumedAt,
                l.TotalPureAlcoholGrams,
                l.TotalVolumeCl,
                l.EffectiveAbv,
                l.Notes,
                null,
                l.StomachState,
                l.TotalKcal))
            .ToListAsync(ct);

        var waterLogs = await context.WaterLogs
            .AsNoTracking()
            .Where(w => w.UserId == userId && w.ConsumedAt >= twelveHoursAgo && w.ConsumedAt <= now)
            .Select(w => new WaterEventInput(w.Id, w.AmountCl, w.ConsumedAt))
            .ToListAsync(ct);

        var bacResult = bacCalculator.ComputeRollingBac(
            user.WeightKg,
            user.HeightCm,
            user.Sex,
            user.BirthYear,
            pastEvents,
            waterLogs,
            now);

        var bacStatus = new BacStatusDto(
            userId,
            now,
            bacResult.CurrentBacGramsPerDl,
            bacResult.CurrentBacGramsPerLiter,
            bacResult.SafetyLevel,
            bacResult.SafetyMessage,
            bacResult.EstimatedSoberAt,
            bacResult.TotalAlcoholGramsLast12h,
            pastEvents,
            bacResult.Timeline,
            bacResult.HangoverRiskPercent,
            bacResult.ResponsibleDrinkingScore,
            bacResult.TotalKcalLast12h,
            bacResult.TotalWaterClLast12h,
            bacResult.WaterLogsCountLast12h,
            waterLogs);

        return new LoggedDrinkOutcome(drinkLog, bacStatus);
    }
}
