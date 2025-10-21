using MediatR;
using PagueVeloz.Application.DTOs;
using PagueVeloz.Application.Queries.UserQueries;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.Repositories;
using PagueVeloz.Domain.ValueObjects;

namespace PagueVeloz.Application.Handlers;

public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserDto?>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetUserByIdQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<UserDto?> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(request.UserId, cancellationToken);
        
        if (user == null)
            return null;

        return new UserDto(
            user.Id,
            user.Name,
            user.Email.Value,
            user.Balance.Amount,
            user.IsActive,
            user.CreatedAt,
            user.LastLoginAt
        );
    }
}

public class GetUserByEmailQueryHandler : IRequestHandler<GetUserByEmailQuery, UserDto?>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetUserByEmailQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<UserDto?> Handle(GetUserByEmailQuery request, CancellationToken cancellationToken)
    {
        var email = new Email(request.Email);
        var user = await _unitOfWork.Users.GetByEmailAsync(email, cancellationToken);
        
        if (user == null)
            return null;

        return new UserDto(
            user.Id,
            user.Name,
            user.Email.Value,
            user.Balance.Amount,
            user.IsActive,
            user.CreatedAt,
            user.LastLoginAt
        );
    }
}

public class GetUsersQueryHandler : IRequestHandler<GetUsersQuery, IEnumerable<UserDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetUsersQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<UserDto>> Handle(GetUsersQuery request, CancellationToken cancellationToken)
    {
        var users = await _unitOfWork.Users.GetAllAsync(cancellationToken);
        
        return users
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(user => new UserDto(
                user.Id,
                user.Name,
                user.Email.Value,
                user.Balance.Amount,
                user.IsActive,
                user.CreatedAt,
                user.LastLoginAt
            ));
    }
}

public class SearchUsersQueryHandler : IRequestHandler<SearchUsersQuery, IEnumerable<UserDto>>
{
    private readonly IUnitOfWork _unitOfWork;

    public SearchUsersQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<UserDto>> Handle(SearchUsersQuery request, CancellationToken cancellationToken)
    {
        var users = await _unitOfWork.Users.SearchByNameAsync(request.SearchTerm, cancellationToken);
        
        return users.Select(user => new UserDto(
            user.Id,
            user.Name,
            user.Email.Value,
            user.Balance.Amount,
            user.IsActive,
            user.CreatedAt,
            user.LastLoginAt
        ));
    }
}

public class GetUserBalanceQueryHandler : IRequestHandler<GetUserBalanceQuery, decimal>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetUserBalanceQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<decimal> Handle(GetUserBalanceQuery request, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(request.UserId, cancellationToken);
        
        if (user == null)
            throw new DomainException($"Usuário {request.UserId} não encontrado");

        return user.Balance.Amount;
    }
}
