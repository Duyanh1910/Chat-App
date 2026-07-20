namespace ChatApp.Domain.Common;

public abstract class BaseEntity
{
    protected BaseEntity()
    {
        var now = DateTimeOffset.UtcNow;

        Id = Guid.NewGuid();
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; protected set; }

    public DateTimeOffset CreatedAt { get; protected set; }

    public DateTimeOffset UpdatedAt { get; protected set; }

    protected void MarkUpdated()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
