using ChatApp.Domain.Entities;

namespace ChatApp.Domain.UnitTests.Entities;

public sealed class RoleTests
{
    [Fact]
    public void Constructor_TrimsRoleName()
    {
        var role = new Role("  Admin  ");

        Assert.Equal(Role.AdminName, role.Name);
    }

    [Fact]
    public void UserRole_ConnectsUserAndRoleIdentifiers()
    {
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        var userRole = new UserRole(userId, roleId);

        Assert.Equal(userId, userRole.UserId);
        Assert.Equal(roleId, userRole.RoleId);
    }
}
