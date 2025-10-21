using MediatR;
using PagueVeloz.Application.Services;

namespace PagueVeloz.Infrastructure.Services;

public class EventPublishingService : IEventPublishingService
{
    private readonly IMediator _mediator;

    public EventPublishingService(IMediator mediator)
    {
        _mediator = mediator;
    }

    public async Task PublishAsync<T>(T domainEvent, CancellationToken cancellationToken = default) where T : class
    {
        if (domainEvent == null) return;

        try
        {
            await _mediator.Publish(domainEvent, cancellationToken);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Erro ao publicar evento {typeof(T).Name}: {ex.Message}");
            
            throw;
        }
    }

    public async Task PublishAllAsync(IEnumerable<object> domainEvents, CancellationToken cancellationToken = default)
    {
        if (domainEvents == null || !domainEvents.Any()) return;

        var tasks = domainEvents.Select(async domainEvent =>
        {
            try
            {
                await _mediator.Publish(domainEvent, cancellationToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao publicar evento {domainEvent.GetType().Name}: {ex.Message}");
            }
        });

        await Task.WhenAll(tasks);
    }
}