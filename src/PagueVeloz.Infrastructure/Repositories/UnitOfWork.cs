using Microsoft.EntityFrameworkCore.Storage;
using PagueVeloz.Domain.Repositories;
using PagueVeloz.Infrastructure.Data;

namespace PagueVeloz.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly PagueVelozDbContext _context;
    private IDbContextTransaction? _transaction;
    private bool _disposed = false;
    private readonly bool _useInMemory;

    public UnitOfWork(PagueVelozDbContext context)
    {
        _context = context;
        Users = new UserRepository(_context);
        Transactions = new TransactionRepository(_context);
        Accounts = new AccountRepository(_context);
        _useInMemory = (_context.Database.ProviderName ?? string.Empty)
            .Contains("InMemory", StringComparison.OrdinalIgnoreCase);
    }

    public IUserRepository Users { get; private set; }
    public ITransactionRepository Transactions { get; private set; }
    public IAccountRepository Accounts { get; private set; }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_useInMemory)
            return; 

        if (_transaction != null)
            throw new InvalidOperationException("Uma transação já está em andamento");

        _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_useInMemory)
            return;

        if (_transaction == null)
            throw new InvalidOperationException("Nenhuma transação ativa encontrada");

        try
        {
            await _transaction.CommitAsync(cancellationToken);
        }
        finally
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_useInMemory)
            return;

        if (_transaction == null)
            throw new InvalidOperationException("Nenhuma transação ativa encontrada");

        try
        {
            await _transaction.RollbackAsync(cancellationToken);
        }
        finally
        {
            await _transaction.DisposeAsync();
            _transaction = null;
        }
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _transaction?.Dispose();
            _context.Dispose();
        }
        _disposed = true;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}