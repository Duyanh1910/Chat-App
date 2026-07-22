using ChatApp.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace ChatApp.Application.Authorization;

public sealed class UserRoleService(IApplicationDbContext db) : IUserRoleService
{
    public Task<bool> IsInRoleAsync(
        Guid userId,
        string roleName,
        CancellationToken cancellationToken)
    {
        return db.UserRoles
            .AsNoTracking()
            .AnyAsync(
                userRole => userRole.UserId == userId && userRole.Role.Name == roleName,
                cancellationToken);
    }
}
