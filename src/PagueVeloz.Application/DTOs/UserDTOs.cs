namespace PagueVeloz.Application.DTOs;

public record CreateUserRequest(
    string Name,
    string Email,
    string Password
);

public record UpdateUserRequest(
    string Name
);

public record LoginRequest(
    string Email,
    string Password
);

public record UserDto(
    Guid Id,
    string Name,
    string Email,
    decimal Balance,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt
);

public record AuthResponseDto(
    string Token,
    UserDto User
);

public record UserResponse(
    Guid Id,
    string Name,
    string Email,
    decimal Balance,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? LastLoginAt
);

public record LoginResponse(
    string Token,
    UserResponse User
);