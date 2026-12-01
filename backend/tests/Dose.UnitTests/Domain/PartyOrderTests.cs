using Dose.Domain.Common;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using FluentAssertions;

namespace Dose.UnitTests.Domain;

public class PartyOrderTests
{
    [Fact]
    public void PartyOrder_ProgressionAndIdempotentServed_EnforcesInvariants()
    {
        var partyId = Guid.NewGuid();
        var guestId = Guid.NewGuid();
        var bartenderId = Guid.NewGuid();
        var drinkLogId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var order = new PartyOrder(partyId, guestId, Guid.NewGuid(), "Negroni");
        order.Status.Should().Be(PartyOrderStatus.Pending);

        order.StartPreparing(bartenderId);
        order.Status.Should().Be(PartyOrderStatus.Preparing);

        order.MarkReady(bartenderId);
        order.Status.Should().Be(PartyOrderStatus.Ready);

        order.MarkServed(bartenderId, drinkLogId, now);
        order.Status.Should().Be(PartyOrderStatus.Served);
        order.AutoLoggedDrinkLogId.Should().Be(drinkLogId);
        order.ServedAtUtc.Should().Be(now);

        var secondServe = () => order.MarkServed(bartenderId, Guid.NewGuid(), now.AddMinutes(1));
        secondServe.Should().Throw<DomainException>();

        var cancelAfterServe = () => order.Cancel();
        cancelAfterServe.Should().Throw<DomainException>();
    }

    [Fact]
    public void PartyOrder_Cancel_PreventsSubsequentServing()
    {
        var order = new PartyOrder(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Spritz");
        order.Cancel();
        order.Status.Should().Be(PartyOrderStatus.Cancelled);

        var serveCancelled = () => order.MarkServed(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);
        serveCancelled.Should().Throw<DomainException>();
    }
}
