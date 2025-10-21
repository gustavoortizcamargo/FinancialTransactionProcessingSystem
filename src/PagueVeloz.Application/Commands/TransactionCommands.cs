using MediatR;
using PagueVeloz.Application.DTOs;

namespace PagueVeloz.Application.Commands.TransactionCommands;

public record CreateTransactionCommand(
    Guid SenderId,
    Guid ReceiverId,
    decimal Amount,
    string? Description = null
) : IRequest<TransactionResponse>;

public record UpdateTransactionCommand(
    Guid Id,
    Guid UserId,
    string? Description
) : IRequest<TransactionResponse>;

public record DeleteTransactionCommand(
    Guid Id,
    Guid UserId
) : IRequest;

public record ProcessTransactionCommand(
    Guid TransactionId
) : IRequest<TransactionResponse>;

public record DepositCommand(
    Guid UserId,
    decimal Amount,
    string? Description
) : IRequest<TransactionResponse>;

public record WithdrawCommand(
    Guid UserId,
    decimal Amount,
    string? Description
) : IRequest<TransactionResponse>;

public record TransferCommand(
    Guid SenderId,
    Guid ReceiverId,
    decimal Amount,
    string? Description
) : IRequest<TransactionResponse>;

public record RetryFailedTransactionCommand(
    Guid TransactionId
) : IRequest<TransactionResponse>;

public record CancelTransactionCommand(
    Guid TransactionId,
    string Reason
) : IRequest<TransactionResponse>;