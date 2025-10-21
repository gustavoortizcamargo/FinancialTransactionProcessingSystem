using MediatR;
using PagueVeloz.Application.DTOs;
using PagueVeloz.Application.Queries.AccountQueries;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.Repositories;

namespace PagueVeloz.Application.Handlers.AccountQueryHandlers;

public class GetAccountByIdQueryHandler : IRequestHandler<GetAccountByIdQuery, AccountResponse>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAccountByIdQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<AccountResponse> Handle(GetAccountByIdQuery request, CancellationToken cancellationToken)
    {
        var account = await _unitOfWork.Accounts.GetByAccountIdAsync(request.AccountId, cancellationToken);
        
        if (account == null)
            throw new DomainException($"Conta {request.AccountId} não encontrada");

        return new AccountResponse
        {
            Id = account.Id,
            AccountId = account.AccountId,
            CustomerId = account.CustomerId,
            Balance = (long)(account.Balance.Amount * 100),
            ReservedBalance = (long)(account.ReservedBalance.Amount * 100),
            AvailableBalance = (long)(account.GetAvailableBalance().Amount * 100),
            CreditLimit = (long)(account.CreditLimit.Amount * 100),
            Currency = account.Currency,
            Status = account.Status.ToString(),
            CreatedAt = account.CreatedAt,
            UpdatedAt = account.UpdatedAt
        };
    }
}

public class GetAccountsByCustomerIdQueryHandler : IRequestHandler<GetAccountsByCustomerIdQuery, IEnumerable<AccountResponse>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetAccountsByCustomerIdQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<AccountResponse>> Handle(GetAccountsByCustomerIdQuery request, CancellationToken cancellationToken)
    {
        var accounts = await _unitOfWork.Accounts.GetByCustomerIdAsync(request.CustomerId, cancellationToken);

        return accounts.Select(account => new AccountResponse
        {
            Id = account.Id,
            AccountId = account.AccountId,
            CustomerId = account.CustomerId,
            Balance = (long)(account.Balance.Amount * 100),
            ReservedBalance = (long)(account.ReservedBalance.Amount * 100),
            AvailableBalance = (long)(account.GetAvailableBalance().Amount * 100),
            CreditLimit = (long)(account.CreditLimit.Amount * 100),
            Currency = account.Currency,
            Status = account.Status.ToString(),
            CreatedAt = account.CreatedAt,
            UpdatedAt = account.UpdatedAt
        });
    }
}
