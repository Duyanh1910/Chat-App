using ChatApp.Application.AuditLogs.Queries;
using ChatApp.Application.Authentication.Commands.Login;
using ChatApp.Application.Authorization;
using ChatApp.Application.Common.Exceptions;
using ChatApp.Application.Conversations.Commands.DestroyConversation;
using ChatApp.Application.Conversations.Commands.TransferConversationRole;
using ChatApp.Application.Conversations.Queries.GetConversations;
using ChatApp.Domain.Entities;
using ChatApp.Domain.Enums;
using ChatApp.Infrastructure.Authentication;
using ChatApp.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AuditLogEntity = ChatApp.Domain.Entities.AuditLog;

namespace ChatApp.Api.IntegrationTests.Authorization;

public sealed class RoleBasedAccessControlTests
{
    [Fact]
    public async Task DevelopmentSeeder_CreatesOneAdminUserAndRole_Idempotently()
    {
        await using var db = CreateDbContext();

        await DevelopmentDataSeeder.SeedAsync(db, "TestPassword123!");
        await DevelopmentDataSeeder.SeedAsync(db, "TestPassword123!");

        var admin = await db.Users
            .Include(user => user.UserRoles)
            .ThenInclude(userRole => userRole.Role)
            .SingleAsync(user => user.Email == DevelopmentDataSeeder.AdminEmail);

        Assert.Equal(DevelopmentDataSeeder.AdminUsername, admin.Username);
        Assert.Single(admin.UserRoles);
        Assert.Equal(Role.AdminName, admin.UserRoles.Single().Role.Name);
        Assert.Equal(1, await db.Roles.CountAsync(role => role.Name == Role.AdminName));
    }

    [Fact]
    public async Task Login_ReturnsAssignedSystemRoles()
    {
        await using var db = CreateDbContext();
        const string password = "TestPassword123!";
        var (admin, _) = await AddAdminAsync(db, password);
        var handler = new LoginCommandHandler(db, new AspNetCorePasswordVerifier());

        var result = await handler.ExecuteAsync(
            new LoginCommand(admin.Email, password, DateTimeOffset.UtcNow.AddHours(1)),
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Contains(Role.AdminName, result.Roles);
    }

    [Fact]
    public async Task SystemAdmin_CanListAndDeleteDirectConversation_WithoutBeingParticipant()
    {
        await using var db = CreateDbContext();
        var (admin, roleService) = await AddAdminAsync(db);
        var firstUser = new User("first", "first@example.com", "hash");
        var secondUser = new User("second", "second@example.com", "hash");
        var conversation = new Conversation(ConversationType.Direct, firstUser.Id);
        db.Users.AddRange(firstUser, secondUser);
        db.Conversations.Add(conversation);
        db.ConversationParticipants.AddRange(
            new ConversationParticipant(conversation.Id, firstUser.Id, ConversationRole.Member),
            new ConversationParticipant(conversation.Id, secondUser.Id, ConversationRole.Member));
        await db.SaveChangesAsync(CancellationToken.None);

        var conversations = await new GetConversationsQueryHandler(db, roleService)
            .ExecuteAsync(
                new GetConversationsQuery(admin.Id, 1, 20),
                CancellationToken.None);

        Assert.Contains(conversations.Items, item => item.Id == conversation.Id);

        await new DestroyConversationCommandHandler(db, roleService)
            .ExecuteAsync(
                new DestroyConversationCommand(conversation.Id, admin.Id),
                CancellationToken.None);

        Assert.False(await db.Conversations.AnyAsync(
            item => item.Id == conversation.Id,
            CancellationToken.None));
    }

    [Fact]
    public async Task SystemAdmin_TransfersGroupOwnership_AndDemotesPreviousOwner()
    {
        await using var db = CreateDbContext();
        var (admin, roleService) = await AddAdminAsync(db);
        var owner = new User("owner", "owner@example.com", "hash");
        var successor = new User("successor", "successor@example.com", "hash");
        var conversation = new Conversation(ConversationType.Group, owner.Id, "Team");
        var ownerParticipant = new ConversationParticipant(
            conversation.Id,
            owner.Id,
            ConversationRole.Owner);
        var successorParticipant = new ConversationParticipant(
            conversation.Id,
            successor.Id,
            ConversationRole.Member);
        db.Users.AddRange(owner, successor);
        db.Conversations.Add(conversation);
        db.ConversationParticipants.AddRange(ownerParticipant, successorParticipant);
        await db.SaveChangesAsync(CancellationToken.None);

        await new TransferConversationRoleCommandHandler(db, roleService)
            .ExecuteAsync(
                new TransferConversationRoleCommand(
                    conversation.Id,
                    admin.Id,
                    successor.Id,
                    ConversationRole.Owner),
                CancellationToken.None);

        Assert.Equal(ConversationRole.Admin, ownerParticipant.Role);
        Assert.Equal(ConversationRole.Owner, successorParticipant.Role);
    }

    [Fact]
    public async Task AuditQueries_FilterByActor_AndReturnUsernameInListAndDetail()
    {
        await using var db = CreateDbContext();
        var (admin, roleService) = await AddAdminAsync(db);
        var actor = new User("DemoActor", "actor@example.com", "hash");
        var auditLog = new AuditLogEntity(
            actor.Id,
            typeof(User).FullName!,
            EventType.Modified.ToString(),
            "RenameConversationEndpoint",
            nameof(Conversation),
            Guid.NewGuid(),
            "abc1234",
            "{}",
            "{}",
            "https://localhost/api/conversations/{conversationId}",
            "127.0.0.1",
            "test-agent",
            "abcdef1");
        db.Users.Add(actor);
        db.AuditLogs.Add(auditLog);
        await db.SaveChangesAsync(CancellationToken.None);

        var list = await new GetAuditLogQueryHandler(db, roleService).ExecuteAsync(
            new GetAuditLogQuery(
                admin.Id,
                actor.Id,
                "actor",
                EventType.Modified,
                nameof(Conversation),
                auditLog.AuditableId,
                null,
                null,
                null,
                null,
                1,
                20),
            CancellationToken.None);
        var detail = await new GetAuditLogByIdQueryHandler(db, roleService).ExecuteAsync(
            new GetAuditLogByIdQuery(admin.Id, auditLog.Id),
            CancellationToken.None);

        var item = Assert.Single(list.Items);
        Assert.Equal(actor.Username, item.Username);
        Assert.NotNull(detail);
        Assert.Equal(actor.Username, detail.Username);
    }

    [Fact]
    public async Task AuditQueries_RejectNonAdminUsers_InApplicationLayer()
    {
        await using var db = CreateDbContext();
        var user = new User("member", "member@example.com", "hash");
        db.Users.Add(user);
        await db.SaveChangesAsync(CancellationToken.None);
        var roleService = new UserRoleService(db);

        var listHandler = new GetAuditLogQueryHandler(db, roleService);
        var detailHandler = new GetAuditLogByIdQueryHandler(db, roleService);

        await Assert.ThrowsAsync<ForbiddenOperationException>(() => listHandler.ExecuteAsync(
            new GetAuditLogQuery(
                user.Id,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                1,
                20),
            CancellationToken.None));
        await Assert.ThrowsAsync<ForbiddenOperationException>(() => detailHandler.ExecuteAsync(
            new GetAuditLogByIdQuery(user.Id, Guid.NewGuid()),
            CancellationToken.None));
    }

    private static ApplicationDbContext CreateDbContext()
    {
        var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
        InMemoryDbContextOptionsExtensions.UseInMemoryDatabase(
            optionsBuilder,
            Guid.NewGuid().ToString());

        return new ApplicationDbContext(optionsBuilder.Options);
    }

    private static async Task<(User Admin, UserRoleService RoleService)> AddAdminAsync(
        ApplicationDbContext db,
        string password = "hash")
    {
        var role = new Role(Role.AdminName);
        var admin = new User("admin", "admin@example.com", string.Empty);
        if (password != "hash")
        {
            var hasher = new PasswordHasher<User>();
            admin.ChangePasswordHash(hasher.HashPassword(admin, password));
        }
        else
        {
            admin.ChangePasswordHash(password);
        }

        db.Roles.Add(role);
        db.Users.Add(admin);
        db.UserRoles.Add(new UserRole(admin.Id, role.Id));
        await db.SaveChangesAsync(CancellationToken.None);

        return (admin, new UserRoleService(db));
    }
}
