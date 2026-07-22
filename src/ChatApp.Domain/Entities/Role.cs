using ChatApp.Domain.Common;

namespace ChatApp.Domain.Entities;

public sealed class Role : BaseEntity
{
    public const string AdminName = "Admin";
    public const int NameMaxLength = 50;

    private Role()
    {
    }

    public Role(string name)
    {
        Name = name.Trim();
    }

    public string Name { get; private set; } = string.Empty;

    public ICollection<UserRole> UserRoles { get; private set; } = new List<UserRole>();
}
