using MediatR;
using PagueVeloz.Application.DTOs;

namespace PagueVeloz.Application.Queries.UserQueries;

public record GetUserByIdQuery(
    Guid UserId
) : IRequest<UserDto?>;

public record GetUserByEmailQuery(
    string Email
) : IRequest<UserDto?>;

public record GetUsersQuery(
    int PageNumber,
    int PageSize
) : IRequest<IEnumerable<UserDto>>;

public record SearchUsersQuery(
    string SearchTerm
) : IRequest<IEnumerable<UserDto>>;

public record GetUserBalanceQuery(
    Guid UserId
) : IRequest<decimal>;