using MediatR;
using PagueVeloz.Application.DTOs;
using PagueVeloz.Application.Queries.TransactionQueries;
using PagueVeloz.Domain.Repositories;

namespace PagueVeloz.Application.Handlers;

public class GetTransactionByIdQueryHandler : IRequestHandler<GetTransactionByIdQuery, TransactionResponse?>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetTransactionByIdQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<TransactionResponse?> Handle(GetTransactionByIdQuery request, CancellationToken cancellationToken)
    {
        var transaction = await _unitOfWork.Transactions.GetByIdAsync(request.TransactionId, cancellationToken);
        
        if (transaction == null)
            return null;

        return new TransactionResponse(
            transaction.Id,
            transaction.SenderId,
            transaction.ReceiverId,
            transaction.Amount.Amount,
            transaction.Description,
            transaction.Type,
            transaction.Status,
            transaction.CreatedAt,
            transaction.ProcessedAt,
            transaction.FailureReason
        );
    }
}

public class GetUserTransactionsQueryHandler : IRequestHandler<GetUserTransactionsQuery, IEnumerable<TransactionResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetUserTransactionsQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<TransactionResponse>> Handle(GetUserTransactionsQuery request, CancellationToken cancellationToken)
    {
        var transactions = await _unitOfWork.Transactions.GetAllAsync(cancellationToken);
        
        return transactions.Select(t => new TransactionResponse(
            t.Id,
            t.SenderId,
            t.ReceiverId,
            t.Amount.Amount,
            t.Description,
            t.Type,
            t.Status,
            t.CreatedAt,
            t.ProcessedAt,
            t.FailureReason
        ));
    }
}

public class GetTransactionStatsQueryHandler : IRequestHandler<GetTransactionStatsQuery, decimal>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetTransactionStatsQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<decimal> Handle(GetTransactionStatsQuery request, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(request.UserId, cancellationToken);
        return user?.Balance.Amount ?? 0;
    }
}

public class GetPendingTransactionsQueryHandler : IRequestHandler<GetPendingTransactionsQuery, IEnumerable<TransactionResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetPendingTransactionsQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<TransactionResponse>> Handle(GetPendingTransactionsQuery request, CancellationToken cancellationToken)
    {
        var transactions = await _unitOfWork.Transactions.GetAllAsync(cancellationToken);
        
        return transactions.Select(t => new TransactionResponse(
            t.Id,
            t.SenderId,
            t.ReceiverId,
            t.Amount.Amount,
            t.Description,
            t.Type,
            t.Status,
            t.CreatedAt,
            t.ProcessedAt,
            t.FailureReason
        ));
    }
}

public class GetFailedTransactionsQueryHandler : IRequestHandler<GetFailedTransactionsQuery, IEnumerable<TransactionResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetFailedTransactionsQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<TransactionResponse>> Handle(GetFailedTransactionsQuery request, CancellationToken cancellationToken)
    {
        var transactions = await _unitOfWork.Transactions.GetAllAsync(cancellationToken);
        
        return transactions.Select(t => new TransactionResponse(
            t.Id,
            t.SenderId,
            t.ReceiverId,
            t.Amount.Amount,
            t.Description,
            t.Type,
            t.Status,
            t.CreatedAt,
            t.ProcessedAt,
            t.FailureReason
        ));
    }
}