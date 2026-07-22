using ChatApp.Domain.Common;

namespace ChatApp.Domain.Entities;

public sealed class User : BaseEntity
{
    public const int UsernameMaxLength = 50;
    public const int EmailMaxLength = 254;
    public const int PasswordHashMaxLength = 512;

    private User()
    {
    }

    public User(string username, string email, string passwordHash)
    {
        Username = username.Trim();
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
    }

    public string Username { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public ICollection<Conversation> CreatedConversations { get; private set; } = new List<Conversation>();

    public ICollection<ConversationParticipant> ConversationParticipants { get; private set; } =
        new List<ConversationParticipant>();

    public ICollection<Message> SentMessages { get; private set; } = new List<Message>();

    public ICollection<MessageReaction> MessageReactions { get; private set; } = new List<MessageReaction>();

    public ICollection<AuthSession> AuthSessions { get; private set; } = new List<AuthSession>();

    public ICollection<UserRole> UserRoles { get; private set; } = new List<UserRole>();

    public void UpdateProfile(string username, string email)
    {
        Username = username.Trim();
        Email = email.Trim().ToLowerInvariant();
        MarkUpdated();
    }

    public void ChangePasswordHash(string passwordHash)
    {
        PasswordHash = passwordHash;
        MarkUpdated();
    }
}
