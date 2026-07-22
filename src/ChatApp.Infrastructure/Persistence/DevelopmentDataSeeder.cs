using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Infrastructure.Persistence;

public static class DevelopmentDataSeeder
{
    public const string AdminUsername = "admin";
    public const string AdminEmail = "admin@chatapp.local";

    private static readonly (string Username, string Email)[] DemoUsers =
    [
        ("an", "an@chatapp.local"),
        ("binh", "binh@chatapp.local"),
        ("chi", "chi@chatapp.local"),
        ("dung", "dung@chatapp.local"),
        ("linh", "linh@chatapp.local")
    ];

    public static async Task SeedAsync(
        ApplicationDbContext db,
        string password,
        CancellationToken cancellationToken = default)
    {
        await SeedAdminAsync(db, password, cancellationToken);

        var emails = DemoUsers.Select(item => item.Email).ToArray();
        var existingEmails = await db.Users
            .Where(user => emails.Contains(user.Email))
            .Select(user => user.Email)
            .ToArrayAsync(cancellationToken);
        var hasher = new PasswordHasher<User>();

        foreach (var (username, email) in DemoUsers.Where(item => !existingEmails.Contains(item.Email)))
        {
            var user = new User(username, email, string.Empty);
            user.ChangePasswordHash(hasher.HashPassword(user, password));
            db.Users.Add(user);
        }

        await db.SaveChangesAsync(cancellationToken);

        var users = await db.Users
            .Where(user => emails.Contains(user.Email))
            .ToDictionaryAsync(user => user.Username, cancellationToken);

        var directConversation = await db.Conversations
            .Include(conversation => conversation.Messages)
            .SingleOrDefaultAsync(conversation =>
                conversation.Type == ConversationType.Direct &&
                conversation.Participants.Count == 2 &&
                conversation.Participants.Any(participant => participant.UserId == users["an"].Id) &&
                conversation.Participants.Any(participant => participant.UserId == users["binh"].Id),
                cancellationToken);

        if (directConversation is null)
        {
            directConversation = new Conversation(ConversationType.Direct, users["an"].Id);
            db.Conversations.Add(directConversation);
            db.ConversationParticipants.AddRange(
                new ConversationParticipant(directConversation.Id, users["an"].Id, ConversationRole.Member),
                new ConversationParticipant(directConversation.Id, users["binh"].Id, ConversationRole.Member));
            await db.SaveChangesAsync(cancellationToken);
        }

        if (directConversation.Messages.Count == 0)
        {
            var greeting = new Message(
                directConversation.Id,
                users["an"].Id,
                "Chào Bình, đây là hội thoại mẫu của ChatApp.",
                MessageType.Text);
            var reply = new Message(
                directConversation.Id,
                users["binh"].Id,
                "Chào An! Reply và reaction đã sẵn sàng rồi nhé.",
                MessageType.Text,
                greeting.Id);
            db.Messages.AddRange(greeting, reply);
            db.MessageReactions.AddRange(
                new MessageReaction(greeting.Id, users["binh"].Id, "👍"),
                new MessageReaction(reply.Id, users["an"].Id, "🎉"));
            directConversation.MarkActive();
            await db.SaveChangesAsync(cancellationToken);
        }

        const string groupName = "Nhóm ChatApp";
        var groupConversation = await db.Conversations
            .Include(conversation => conversation.Messages)
            .SingleOrDefaultAsync(conversation =>
                conversation.Type == ConversationType.Group &&
                conversation.Name == groupName,
                cancellationToken);

        if (groupConversation is null)
        {
            groupConversation = new Conversation(
                ConversationType.Group,
                users["chi"].Id,
                groupName);
            db.Conversations.Add(groupConversation);
            foreach (var username in new[] { "an", "chi", "dung", "linh" })
            {
                var role = username == "chi"
                    ? ConversationRole.Owner
                    : ConversationRole.Member;

                db.ConversationParticipants.Add(
                    new ConversationParticipant(groupConversation.Id, users[username].Id, role));
            }

            await db.SaveChangesAsync(cancellationToken);
        }

        if (groupConversation.Messages.Count == 0)
        {
            var welcome = new Message(
                groupConversation.Id,
                users["chi"].Id,
                "Chào mừng mọi người đến với nhóm ChatApp!",
                MessageType.Text);
            db.Messages.Add(welcome);
            db.MessageReactions.AddRange(
                new MessageReaction(welcome.Id, users["an"].Id, "❤️"),
                new MessageReaction(welcome.Id, users["dung"].Id, "❤️"),
                new MessageReaction(welcome.Id, users["linh"].Id, "🎉"));
            groupConversation.MarkActive();
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedAdminAsync(
        ApplicationDbContext db,
        string password,
        CancellationToken cancellationToken)
    {
        var adminRole = await db.Roles
            .SingleOrDefaultAsync(role => role.Name == Role.AdminName, cancellationToken);
        if (adminRole is null)
        {
            adminRole = new Role(Role.AdminName);
            db.Roles.Add(adminRole);
        }

        var adminUser = await db.Users
            .Include(user => user.UserRoles)
            .SingleOrDefaultAsync(user => user.Email == AdminEmail, cancellationToken);
        if (adminUser is null)
        {
            adminUser = new User(AdminUsername, AdminEmail, string.Empty);
            var hasher = new PasswordHasher<User>();
            adminUser.ChangePasswordHash(hasher.HashPassword(adminUser, password));
            db.Users.Add(adminUser);
        }

        if (adminUser.UserRoles.All(userRole => userRole.RoleId != adminRole.Id))
        {
            db.UserRoles.Add(new UserRole(adminUser.Id, adminRole.Id));
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
