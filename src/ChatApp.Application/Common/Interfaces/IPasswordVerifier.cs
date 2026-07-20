using ChatApp.Domain.Entities;

namespace ChatApp.Application.Common.Interfaces;

public interface IPasswordVerifier
{
    bool Verify(User user, string password);
}
