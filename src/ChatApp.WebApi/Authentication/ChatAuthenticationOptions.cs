namespace ChatApp.WebApi.Authentication;

public sealed class ChatAuthenticationOptions
{
    public const string SectionName = "Authentication";

    public int SessionLifetimeHours { get; init; } = 8;

    public int PersistentSessionLifetimeDays { get; init; } = 30;
}
