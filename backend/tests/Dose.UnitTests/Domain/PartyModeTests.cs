using Dose.Domain.Common;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using FluentAssertions;

namespace Dose.UnitTests.Domain;

public class PartyModeTests
{
    [Fact]
    public void Party_Lifecycle_TransitionsAndActivityWorkCorrectly()
    {
        var hostId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var scheduledAt = now.AddHours(2);

        var scheduledParty = new Party("Rooftop", hostId, 30, now, scheduledAt);
        scheduledParty.Status.Should().Be(PartyStatus.Scheduled);
        scheduledParty.StartedAtUtc.Should().BeNull();

        scheduledParty.Activate(scheduledAt);
        scheduledParty.Status.Should().Be(PartyStatus.Active);
        scheduledParty.StartedAtUtc.Should().Be(scheduledAt);
        scheduledParty.LastActivityAtUtc.Should().Be(scheduledAt);

        var later = scheduledAt.AddMinutes(30);
        scheduledParty.RecordActivity(later);
        scheduledParty.LastActivityAtUtc.Should().Be(later);

        scheduledParty.Close(later.AddHours(1));
        scheduledParty.Status.Should().Be(PartyStatus.Closed);
        scheduledParty.ClosedAtUtc.Should().Be(later.AddHours(1));

        var activateAfterClose = () => scheduledParty.Activate(later.AddHours(2));
        activateAfterClose.Should().Throw<DomainException>();
    }

    [Fact]
    public void PartyParticipant_RoleAndRemovalInvariants_AreEnforced()
    {
        var partyId = Guid.NewGuid();
        var guestId = Guid.NewGuid();
        var hostId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var host = new PartyParticipant(partyId, hostId, PartyRole.Host, PartyParticipantStatus.Joined, true, now);
        var hostLeave = () => host.Leave(now);
        hostLeave.Should().Throw<DomainException>();

        var hostDemote = () => host.SetRole(PartyRole.Guest);
        hostDemote.Should().Throw<DomainException>();

        var guest = new PartyParticipant(partyId, guestId, PartyRole.Guest, PartyParticipantStatus.Joined, true, now);
        guest.SetRole(PartyRole.Bartender);
        guest.Role.Should().Be(PartyRole.Bartender);

        var promoteToHost = () => guest.SetRole(PartyRole.Host);
        promoteToHost.Should().Throw<DomainException>();

        guest.Remove(now.AddMinutes(5));
        guest.Status.Should().Be(PartyParticipantStatus.Removed);
        guest.Role.Should().Be(PartyRole.Guest);

        var rejoinAfterRemoved = () => guest.Join(true, now.AddMinutes(10));
        rejoinAfterRemoved.Should().Throw<DomainException>();
    }

    [Fact]
    public void Drink_WithPartyId_IsUnpublishedByDefault()
    {
        var partyId = Guid.NewGuid();
        var partyDrink = new Drink(
            "House Negroni",
            "Bitter party special",
            "[\"Stir with ice\"]",
            "Old Fashioned",
            null,
            Guid.NewGuid(),
            isLockedByCreator: true,
            partyId: partyId);

        partyDrink.PartyId.Should().Be(partyId);
        partyDrink.IsPublished.Should().BeFalse();
    }

    [Fact]
    public void PartyFeaturedDrink_EnforcesDisplayOrderBounds()
    {
        var actLow = () => new PartyFeaturedDrink(Guid.NewGuid(), Guid.NewGuid(), 0);
        var actHigh = () => new PartyFeaturedDrink(Guid.NewGuid(), Guid.NewGuid(), 7);

        actLow.Should().Throw<DomainException>();
        actHigh.Should().Throw<DomainException>();
    }

    [Fact]
    public void Party_UpdateDetails_RenamesActivePartyAndRejectsClosed()
    {
        var now = DateTimeOffset.UtcNow;
        var party = new Party("Initial Name", Guid.NewGuid(), 20, now);

        party.UpdateDetails("Rooftop Sunset", "Bring sunglasses", now.AddMinutes(5));
        party.Name.Should().Be("Rooftop Sunset");
        party.Description.Should().Be("Bring sunglasses");

        party.Close(now.AddHours(1));
        var renameClosed = () => party.UpdateDetails("New Name", null, now.AddHours(2));
        renameClosed.Should().Throw<DomainException>();
    }
}
