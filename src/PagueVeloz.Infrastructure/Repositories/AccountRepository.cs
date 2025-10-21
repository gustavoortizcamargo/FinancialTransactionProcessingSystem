using Microsoft.EntityFrameworkCore;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Repositories;
using PagueVeloz.Infrastructure.Data;

namespace PagueVeloz.Infrastructure.Repositories;

public class AccountRepository : Repository<Account>, IAccountRepository
{
    public AccountRepository(PagueVelozDbContext context) : base(context)
    {
    }

    public async Task<Account?> GetByAccountIdAsync(string accountId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Account>()
            .FirstOrDefaultAsync(a => a.AccountId == accountId, cancellationToken);
    }

    public async Task<IEnumerable<Account>> GetByCustomerIdAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        return await _context.Set<Account>()
            .Where(a => a.CustomerId == customerId)
            .ToListAsync(cancellationToken);
    }

    public async Task<Account?> GetByAccountIdWithLockAsync(string accountId, CancellationToken cancellationToken = default)
    {
        var provider = _context.Database.ProviderName ?? string.Empty;

        if (provider.Contains("InMemory", StringComparison.OrdinalIgnoreCase))
        {
            return await _context.Set<Account>()
                .FirstOrDefaultAsync(a => a.AccountId == accountId, cancellationToken);
        }

        return await _context.Set<Account>()
            .FromSqlRaw("SELECT * FROM \"Accounts\" WHERE \"AccountId\" = {0} FOR UPDATE", accountId)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
