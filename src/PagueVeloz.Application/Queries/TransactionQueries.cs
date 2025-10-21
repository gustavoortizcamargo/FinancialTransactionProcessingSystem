using MediatR;
using PagueVeloz.Application.DTOs;

namespace PagueVeloz.Application.Queries.TransactionQueries;

public record GetTransactionByIdQuery(
    Guid TransactionId,
    Guid UserId
) : IRequest<TransactionResponse?>;

public record GetUserTransactionsQuery(
    Guid UserId,
    int PageNumber = 1,
    int PageSize = 10
) : IRequest<IEnumerable<TransactionResponse>>;

public record GetTransactionStatsQuery(
    Guid UserId,
    DateTime? StartDate = null,
    DateTime? EndDate = null
) : IRequest<decimal>; 

public record GetPendingTransactionsQuery() : IRequest<IEnumerable<TransactionResponse>>;

public record GetFailedTransactionsQuery() : IRequest<IEnumerable<TransactionResponse>>;

public record SearchTransactionsQuery(
    Guid UserId,
    string SearchTerm,
    int PageNumber = 1,
    int PageSize = 10
) : IRequest<IEnumerable<TransactionResponse>>;