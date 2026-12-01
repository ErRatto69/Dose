namespace Dose.Application.Common.Options;

public class PartyLimitsOptions
{
    public const string SectionName = "PartyLimits";

    public int MaxActivePartiesPerUser { get; set; } = 2;
    public int MaxScheduledPartiesPerUser { get; set; } = 5;
    public int MaxScheduleHorizonDays { get; set; } = 30;
    public int MaxParticipantsPerParty { get; set; } = 50;
    public int MaxPartyDrinksPerParty { get; set; } = 25;
    public int MaxOpenOrdersPerGuest { get; set; } = 3;
    public int MaxFeaturedMenuItems { get; set; } = 6;
    public int InactivityTimeoutMinutes { get; set; } = 180;
}
