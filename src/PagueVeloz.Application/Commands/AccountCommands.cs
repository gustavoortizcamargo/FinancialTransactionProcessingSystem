using MediatR;
using PagueVeloz.Application.DTOs;

namespace PagueVeloz.Application.Commands;

public record CreateAccountCommand(
    string AccountId,
    Guid CustomerId,
    long CreditLimit,
    string Currency = "BRL"
) : IRequest<AccountResponse>;

public record ProcessFinancialOperationCommand(
    FinancialOperationRequest Request
) : IRequest<FinancialOperationResponse>;
