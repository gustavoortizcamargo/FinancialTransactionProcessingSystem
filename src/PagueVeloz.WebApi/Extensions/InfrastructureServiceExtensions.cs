using Microsoft.EntityFrameworkCore;
using PagueVeloz.Application.Services;
using PagueVeloz.Domain.Repositories;
using PagueVeloz.Infrastructure.Data;
using PagueVeloz.Infrastructure.Repositories;
using PagueVeloz.Infrastructure.Services;

namespace PagueVeloz.Api.Extensions;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<IPasswordHashService, PasswordHashService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<ITransactionProcessingService, TransactionProcessingService>();
        services.AddScoped<IEventPublishingService, EventPublishingService>();

        return services;
    }
}
