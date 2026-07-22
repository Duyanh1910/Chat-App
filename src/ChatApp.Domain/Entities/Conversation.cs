using ChatApp.Domain.Common;
using ChatApp.Domain.Enums;

namespace ChatApp.Domain.Entities;

public sealed class Conversation : BaseEntity
{
    public const int NameMaxLength = 100;

    private readonly List<ConversationParticipant> _participants = [];

    private Conversation()
    {
    }

    public Conversation(ConversationType type, Guid createdById, string? name = null)
    {
        Type = type;
        CreatedById = createdById;
        Name = NormalizeName(name);
    }

    public ConversationType Type { get; private set; }

    public string? Name { get; private set; }

    public Guid CreatedById { get; private set; }

    public User Creator { get; private set; } = null!;

    public IReadOnlyCollection<ConversationParticipant> Participants => _participants;

    public ICollection<Message> Messages { get; private set; } = new List<Message>();

    public void Rename(string? name)
    {
        Name = NormalizeName(name);
        MarkUpdated();
    }

    public void MarkActive()
    {
        MarkUpdated();
    }

    public ConversationParticipant AddParticipant(
        Guid userId,
        ConversationRole role = ConversationRole.Member)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("UserId cannot be empty.", nameof(userId));
        }

        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), role, "The conversation role is invalid.");
        }

        if (_participants.Any(participant => participant.UserId == userId))
        {
            throw new InvalidOperationException("The user is already a conversation participant.");
        }

        if (Type == ConversationType.Direct)
        {
            if (role != ConversationRole.Member)
            {
                throw new InvalidOperationException("Direct conversation participants must be members.");
            }

            if (_participants.Count >= 2)
            {
                throw new InvalidOperationException("A direct conversation can only have two participants.");
            }
        }

        if (role == ConversationRole.Owner &&
            _participants.Any(participant => participant.Role == ConversationRole.Owner))
        {
            throw new InvalidOperationException("A conversation can only have one owner.");
        }

        var participant = new ConversationParticipant(Id, userId, role);
        _participants.Add(participant);
        MarkActive();
        return participant;
    }

    public ConversationRole ChangeParticipantRole(Guid userId, ConversationRole role)
    {
        EnsureGroupConversation();

        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), role, "The conversation role is invalid.");
        }

        var participant = FindParticipant(userId);
        var previousRole = participant.Role;

        if (previousRole == role)
        {
            return previousRole;
        }

        if (role == ConversationRole.Owner)
        {
            var currentOwner = _participants.SingleOrDefault(
                candidate => candidate.Role == ConversationRole.Owner);

            participant.ChangeRole(ConversationRole.Owner);
            if (currentOwner is not null && currentOwner != participant)
            {
                currentOwner.ChangeRole(ConversationRole.Admin);
            }
        }
        else
        {
            if (previousRole == ConversationRole.Owner)
            {
                throw new InvalidOperationException(
                    "Transfer ownership before changing the current owner's role.");
            }

            participant.ChangeRole(role);
        }

        MarkActive();
        return previousRole;
    }

    public ConversationParticipant RemoveParticipant(Guid userId)
    {
        var participant = FindParticipant(userId);
        _participants.Remove(participant);
        MarkActive();
        return participant;
    }

    private ConversationParticipant FindParticipant(Guid userId)
    {
        return _participants.SingleOrDefault(participant => participant.UserId == userId)
               ?? throw new InvalidOperationException(
                   "The user is not a participant in this conversation.");
    }

    private void EnsureGroupConversation()
    {
        if (Type != ConversationType.Group)
        {
            throw new InvalidOperationException(
                "Participant roles can only be changed in group conversations.");
        }
    }

    private static string? NormalizeName(string? name)
    {
        return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
    }
}
