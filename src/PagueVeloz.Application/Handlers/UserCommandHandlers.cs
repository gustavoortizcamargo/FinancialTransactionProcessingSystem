using MediatR;
using PagueVeloz.Application.Commands.UserCommands;
using PagueVeloz.Application.DTOs;
using PagueVeloz.Application.Services;
using PagueVeloz.Domain.Entities;
using PagueVeloz.Domain.Exceptions;
using PagueVeloz.Domain.Repositories;
using PagueVeloz.Domain.ValueObjects;

namespace PagueVeloz.Application.Handlers;

public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, AuthResponseDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHashService _passwordHashService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IEventPublishingService _eventPublishingService;

    public CreateUserCommandHandler(
        IUnitOfWork unitOfWork, 
        IPasswordHashService passwordHashService,
        IJwtTokenService jwtTokenService,
        IEventPublishingService eventPublishingService)
    {
        _unitOfWork = unitOfWork;
        _passwordHashService = passwordHashService;
        _jwtTokenService = jwtTokenService;
        _eventPublishingService = eventPublishingService;
    }

    public async Task<AuthResponseDto> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        var email = new Email(request.Email);
        var existingUser = await _unitOfWork.Users.GetByEmailAsync(email, cancellationToken);
        
        if (existingUser != null)
            throw new DuplicateEmailException(request.Email);

        var passwordHash = _passwordHashService.HashPassword(request.Password);

        var user = new User(request.Name, email, passwordHash);

        await _unitOfWork.Users.AddAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _eventPublishingService.PublishAllAsync(user.DomainEvents, cancellationToken);
        user.ClearDomainEvents();

        var token = _jwtTokenService.GenerateToken(user.Id, user.Email.Value);

        var userDto = new UserDto(
            user.Id,
            user.Name,
            user.Email.Value,
            user.Balance.Amount,
            user.IsActive,
            user.CreatedAt,
            user.LastLoginAt
        );

        return new AuthResponseDto(token, userDto);
    }
}

public class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, UserDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventPublishingService _eventPublishingService;

    public UpdateUserCommandHandler(IUnitOfWork unitOfWork, IEventPublishingService eventPublishingService)
    {
        _unitOfWork = unitOfWork;
        _eventPublishingService = eventPublishingService;
    }

    public async Task<UserDto> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _unitOfWork.Users.GetByIdAsync(request.Id, cancellationToken);
        
        if (user == null)
            throw new UserNotFoundException(request.Id);

        user.SetName(request.Name);

        await _unitOfWork.Users.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _eventPublishingService.PublishAllAsync(user.DomainEvents, cancellationToken);
        user.ClearDomainEvents();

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

public class LoginCommandHandler : IRequestHandler<LoginCommand, AuthResponseDto>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPasswordHashService _passwordHashService;
    private readonly IJwtTokenService _jwtTokenService;

    public LoginCommandHandler(
        IUnitOfWork unitOfWork, 
        IPasswordHashService passwordHashService,
        IJwtTokenService jwtTokenService)
    {
        _unitOfWork = unitOfWork;
        _passwordHashService = passwordHashService;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<AuthResponseDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var email = new Email(request.Email);
        var user = await _unitOfWork.Users.GetByEmailAsync(email, cancellationToken);
        
        if (user == null || !_passwordHashService.VerifyPassword(request.Password, user.PasswordHash))
            throw new DomainException("Email ou senha inválidos");

        if (!user.IsActive)
            throw new DomainException("Usuário está inativo");

        user.RecordLogin();
        await _unitOfWork.Users.UpdateAsync(user, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var token = _jwtTokenService.GenerateToken(user.Id, user.Email.Value);

        var userDto = new UserDto(
            user.Id,
            user.Name,
            user.Email.Value,
            user.Balance.Amount,
            user.IsActive,
            user.CreatedAt,
            user.LastLoginAt
        );

        return new AuthResponseDto(token, userDto);
    }
}
