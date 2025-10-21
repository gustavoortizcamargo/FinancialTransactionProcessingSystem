namespace PagueVeloz.Application.DTOs;

/// <summary>
/// DTO para operação financeira
/// </summary>
public record FinancialOperationRequest
{
    public string Operation { get; init; } = string.Empty;
    public string AccountId { get; init; } = string.Empty;
    public long Amount { get; init; }
    public string Currency { get; init; } = "BRL";
    public string ReferenceId { get; init; } = string.Empty;
    public Dictionary<string, object>? Metadata { get; init; }    
    public string? TargetAccountId { get; init; } 
    public string? OriginalTransactionId { get; init; }
}

/// <summary>
/// DTO para resposta de operação financeira 
/// </summary>
public record FinancialOperationResponse
{
    public string TransactionId { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public long Balance { get; init; }
    public long ReservedBalance { get; init; }
    public long AvailableBalance { get; init; }
    public DateTime Timestamp { get; init; }
    public string? ErrorMessage { get; init; }
}

/// <summary>
/// DTO para criar uma conta
/// </summary>
public record CreateAccountRequest
{
    public string AccountId { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public long CreditLimit { get; init; }
    public string Currency { get; init; } = "BRL";
}

/// <summary>
/// DTO para resposta de conta
/// </summary>
public record AccountResponse
{
    public Guid Id { get; init; }
    public string AccountId { get; init; } = string.Empty;
    public Guid CustomerId { get; init; }
    public long Balance { get; init; }
    public long ReservedBalance { get; init; }
    public long AvailableBalance { get; init; }
    public long CreditLimit { get; init; }
    public string Currency { get; init; } = "BRL";
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
