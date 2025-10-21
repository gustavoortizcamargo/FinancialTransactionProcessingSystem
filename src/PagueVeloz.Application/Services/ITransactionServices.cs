using PagueVeloz.Domain.Entities;

namespace PagueVeloz.Application.Services;

public interface ITransactionProcessingService
{
    Task<bool> ProcessTransactionAsync(Transaction transaction, CancellationToken cancellationToken = default);
    Task<bool> RetryTransactionAsync(Transaction transaction, CancellationToken cancellationToken = default);
}

public interface IEventPublishingService
{
    Task PublishAsync<T>(T domainEvent, CancellationToken cancellationToken = default) where T : class;
    Task PublishAllAsync(IEnumerable<object> domainEvents, CancellationToken cancellationToken = default);
}