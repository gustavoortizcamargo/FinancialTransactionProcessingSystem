namespace PagueVeloz.Application.Services;

public interface IPasswordHashService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
}

public interface IJwtTokenService
{
    string GenerateToken(Guid userId, string email);
    bool ValidateToken(string token);
    Guid? GetUserIdFromToken(string token);
}