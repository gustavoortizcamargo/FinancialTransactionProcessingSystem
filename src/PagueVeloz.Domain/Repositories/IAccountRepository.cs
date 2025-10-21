using PagueVeloz.Domain.Entities;

namespace PagueVeloz.Domain.Repositories;

public interface IAccountRepository : IRepository<Account>
{
    Task<Account?> GetByAccountIdAsync(string accountId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Account>> GetByCustomerIdAsync(Guid customerId, CancellationToken cancellationToken = default);
    Task<Account?> GetByAccountIdWithLockAsync(string accountId, CancellationToken cancellationToken = default);
}
