using Dose.Domain.Common;
using Dose.Domain.Entities;
using Dose.Domain.Enums;
using FluentAssertions;

namespace Dose.UnitTests.Domain;

public class FriendshipAndCodeTests
{
    [Fact]
    public void FriendCodeGenerator_Generate_ReturnsCanonicalFormattedCode()
    {
        string code1 = FriendCodeGenerator.Generate();
        string code2 = FriendCodeGenerator.Generate();

        code1.Should().MatchRegex("^[0-9A-HJKMNP-TV-Z]{4}-[0-9A-HJKMNP-TV-Z]{4}-[0-9A-HJKMNP-TV-Z]{2}$");
        code2.Should().MatchRegex("^[0-9A-HJKMNP-TV-Z]{4}-[0-9A-HJKMNP-TV-Z]{4}-[0-9A-HJKMNP-TV-Z]{2}$");
        code1.Should().NotBe(code2);
    }

    [Fact]
    public void FriendCodeGenerator_NormalizeAndFormat_HandlesSpacesHyphensAndAmbiguousChars()
    {
        FriendCodeGenerator.NormalizeAndFormat("7k9m 2p4x 8r").Should().Be("7K9M-2P4X-8R");
        FriendCodeGenerator.NormalizeAndFormat("iol0-1234-ab").Should().Be("1010-1234-AB");
        FriendCodeGenerator.NormalizeAndFormat("short").Should().BeNull();
        FriendCodeGenerator.NormalizeAndFormat("7K9M-2P4X-8R-EXTRA").Should().BeNull();
        FriendCodeGenerator.NormalizeAndFormat("7K9M-2P4X-8U").Should().BeNull(); // 'U' is excluded in Crockford Base32
    }

    [Fact]
    public void Friendship_Constructor_EnforcesCanonicalPairAndRejectsSelf()
    {
        var idA = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var idB = Guid.Parse("22222222-2222-2222-2222-222222222222");

        var friendship = new Friendship(idB, idA);

        friendship.UserLowId.Should().Be(idA);
        friendship.UserHighId.Should().Be(idB);
        friendship.RequesterId.Should().Be(idB);
        friendship.AddresseeId.Should().Be(idA);
        friendship.Status.Should().Be(FriendshipStatus.Pending);

        var act = () => new Friendship(idA, idA);
        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Friendship_AcceptAndDecline_EnforceAddresseeAndStatus()
    {
        var requester = Guid.NewGuid();
        var addressee = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var f = new Friendship(requester, addressee);

        var wrongAccept = () => f.Accept(requester, now);
        wrongAccept.Should().Throw<DomainException>();

        f.Decline(addressee, now);
        f.Status.Should().Be(FriendshipStatus.Declined);

        // Resend from either user after decline
        f.ResendRequest(addressee, now.AddMinutes(1));
        f.Status.Should().Be(FriendshipStatus.Pending);
        f.RequesterId.Should().Be(addressee);
        f.AddresseeId.Should().Be(requester);

        f.Accept(requester, now.AddMinutes(2));
        f.Status.Should().Be(FriendshipStatus.Accepted);
    }

    [Fact]
    public void Friendship_Block_PreventsResend()
    {
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        var f = new Friendship(userA, userB);
        f.Block(userB, now);

        f.Status.Should().Be(FriendshipStatus.Blocked);
        f.BlockedByUserId.Should().Be(userB);

        var resendAct = () => f.ResendRequest(userA, now.AddMinutes(1));
        resendAct.Should().Throw<DomainException>();
    }

    [Fact]
    public void Notification_MarkAsRead_IsIdempotent()
    {
        var n = new Notification(Guid.NewGuid(), NotificationType.FriendRequestReceived, "Title", "Body");
        var firstRead = DateTimeOffset.UtcNow;
        var secondRead = firstRead.AddMinutes(5);

        n.MarkAsRead(firstRead);
        n.IsRead.Should().BeTrue();
        n.ReadAtUtc.Should().Be(firstRead);

        n.MarkAsRead(secondRead);
        n.ReadAtUtc.Should().Be(firstRead);
    }
}
