using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.ValueObjects;

namespace PagueVeloz.Domain.Repositories;

public interface IUserRepository : IRepository<User>
{
    Task<User?> GetByEmailAsync(Email email, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(Email email, CancellationToken cancellationToken = default);
    Task<IEnumerable<User>> GetActiveUsersAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<User>> SearchByNameAsync(string name, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailWithTransactionsAsync(Email email, CancellationToken cancellationToken = default);
}