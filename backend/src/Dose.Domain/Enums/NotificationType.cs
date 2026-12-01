namespace Dose.Domain.Enums;

public enum NotificationType
{
    FriendRequestReceived,
    FriendRequestAccepted,
    PartyInviteReceived,
    PartyBartenderAssigned,
    PartyBartenderRevoked,
    PartyOrderPlaced,
    PartyOrderPreparing,
    PartyOrderReady,
    PartyOrderServed,
    PartyOrderCancelled,
    PartyClosed
}
