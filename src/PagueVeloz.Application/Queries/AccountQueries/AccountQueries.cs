using MediatR;
using PagueVeloz.Application.DTOs;

namespace PagueVeloz.Application.Queries.AccountQueries;

public record GetAccountByIdQuery(string AccountId) : IRequest<AccountResponse>;

public record GetAccountsByCustomerIdQuery(Guid CustomerId) : IRequest<IEnumerable<AccountResponse>>;
