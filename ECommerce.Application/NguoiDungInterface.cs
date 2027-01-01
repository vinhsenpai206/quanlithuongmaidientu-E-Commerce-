using ECommerce.Domain;

namespace ECommerce.Application;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<bool> CreateAsync(User user);
    Task<User?> GetByIdAsync(long id);
    Task IncrementTokenVersionAsync(long id);
}