using ChatApp.Domain.Common;

namespace ChatApp.Domain.Entities;

public sealed class Conversation : BaseEntity
{
    public const int NameMaxLength = 100;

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

    public ICollection<ConversationParticipant> Participants { get; private set; } =
        new List<ConversationParticipant>();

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

    private static string? NormalizeName(string? name)
    {
        return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
    }
}
