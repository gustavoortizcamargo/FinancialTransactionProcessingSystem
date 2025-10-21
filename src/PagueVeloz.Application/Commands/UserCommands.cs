using MediatR;
using PagueVeloz.Application.DTOs;

namespace PagueVeloz.Application.Commands.UserCommands;

public record CreateUserCommand(
    string Name,
    string Email,
    string Password
) : IRequest<AuthResponseDto>;

public record UpdateUserCommand(
    Guid Id,
    string Name
) : IRequest<UserDto>;

public record LoginCommand(
    string Email,
    string Password
) : IRequest<AuthResponseDto>;

public record DeleteUserCommand(
    Guid Id
) : IRequest;