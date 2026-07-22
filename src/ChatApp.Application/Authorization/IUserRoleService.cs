namespace ChatApp.Application.Authorization;

public interface IUserRoleService
{
    Task<bool> IsInRoleAsync(
        Guid userId,
        string roleName,
        CancellationToken cancellationToken);
}
