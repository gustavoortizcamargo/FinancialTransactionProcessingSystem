using PagueVeloz.Domain.Entities;

namespace PagueVeloz.Domain.Repositories;

public interface ITransactionRepository : IRepository<Transaction>
{
    Task<IEnumerable<Transaction>> GetByUserIdAsync(Guid userId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);
    Task<IEnumerable<Transaction>> GetBySenderIdAsync(Guid senderId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Transaction>> GetByReceiverIdAsync(Guid receiverId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Transaction>> GetByStatusAsync(TransactionStatus status, CancellationToken cancellationToken = default);
    Task<IEnumerable<Transaction>> GetPendingTransactionsAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<Transaction>> GetFailedTransactionsForRetryAsync(CancellationToken cancellationToken = default);
    Task<decimal> GetTotalTransactionAmountByUserAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default);
    Task<int> GetTransactionCountByUserAsync(Guid userId, DateTime? startDate = null, DateTime? endDate = null, CancellationToken cancellationToken = default);
    Task<Transaction?> GetByExternalTransactionIdAsync(string externalTransactionId, CancellationToken cancellationToken = default);
}