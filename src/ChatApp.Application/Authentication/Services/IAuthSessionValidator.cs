namespace ChatApp.Application.Authentication.Services;

public interface IAuthSessionValidator
{
    Task<bool> IsActiveAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}
