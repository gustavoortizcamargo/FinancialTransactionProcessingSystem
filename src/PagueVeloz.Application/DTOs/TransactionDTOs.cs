using PagueVeloz.Domain.Entities;

namespace PagueVeloz.Application.DTOs;

public record CreateTransactionRequest(
    Guid ReceiverId,
    decimal Amount,
    string? Description
);

public record DepositRequest(
    decimal Amount,
    string? Description
);

public record TransactionDto(
    Guid Id,
    Guid SenderId,
    Guid ReceiverId,
    decimal Amount,
    string? Description,
    TransactionType Type,
    TransactionStatus Status,
    DateTime CreatedAt,
    DateTime? ProcessedAt,
    string? FailureReason
);

public record TransactionResponse(
    Guid Id,
    Guid SenderId,
    Guid ReceiverId,
    decimal Amount,
    string? Description,
    TransactionType Type,
    TransactionStatus Status,
    DateTime CreatedAt,
    DateTime? ProcessedAt,
    string? FailureReason
) : TransactionDto(Id, SenderId, ReceiverId, Amount, Description, Type, Status, CreatedAt, ProcessedAt, FailureReason);