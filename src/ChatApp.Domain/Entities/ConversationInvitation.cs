using ChatApp.Domain.Common;
using ChatApp.Domain.Enums;

namespace ChatApp.Domain.Entities;

public sealed class ConversationInvitation : BaseEntity
{
    public const int TokenMaxLength = 128;

    private ConversationInvitation()
    {
    }

    public ConversationInvitation(
        Guid conversationId,
        Guid invitedByUserId,
        string token,
        DateTimeOffset expiresAt,
        int? maxUses = null)
    {
        if (conversationId == Guid.Empty)
        {
            throw new ArgumentException("ConversationId cannot be empty.", nameof(conversationId));
        }

        if (invitedByUserId == Guid.Empty)
        {
            throw new ArgumentException("InvitedByUserId cannot be empty.", nameof(invitedByUserId));
        }

        if (string.IsNullOrWhiteSpace(token))
        {
            throw new ArgumentException("Token cannot be empty.", nameof(token));
        }

        if (maxUses <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxUses), "MaxUses must be greater than 0 when provided.");
        }

        ConversationId = conversationId;
        InvitedByUserId = invitedByUserId;
        Token = token.Trim();
        ExpiresAt = expiresAt;
        MaxUses = maxUses;
        Status = InvitationStatus.Open;
    }

    public Guid ConversationId { get; private set; }

    public Conversation Conversation { get; private set; } = null!;

    public Guid InvitedByUserId { get; private set; }

    public string Token { get; private set; } = string.Empty;

    public InvitationStatus Status { get; private set; } = InvitationStatus.Open;

    public DateTimeOffset ExpiresAt { get; private set; }

    public int? MaxUses { get; private set; }

    public int UsesCount { get; private set; }

    public bool CanUse(DateTimeOffset now)
    {
        return Status == InvitationStatus.Open &&
               ExpiresAt > now &&
               (MaxUses is null || UsesCount < MaxUses);
    }

    public void MarkUsed(DateTimeOffset now)
    {
        if (!CanUse(now))
        {
            throw new InvalidOperationException("Invitation is not available.");
        }

        UsesCount++;
        MarkUpdated();
    }

    public void Cancel()
    {
        if (Status != InvitationStatus.Open)
        {
            throw new InvalidOperationException("Only open invitations can be cancelled.");
        }

        Status = InvitationStatus.Cancelled;
        MarkUpdated();
    }

    public void MarkExpired(DateTimeOffset now)
    {
        if (Status != InvitationStatus.Open)
        {
            throw new InvalidOperationException("Only open invitations can be expired.");
        }

        if (ExpiresAt > now)
        {
            throw new InvalidOperationException("Invitation has not expired.");
        }

        Status = InvitationStatus.Expired;
        MarkUpdated();
    }
}
