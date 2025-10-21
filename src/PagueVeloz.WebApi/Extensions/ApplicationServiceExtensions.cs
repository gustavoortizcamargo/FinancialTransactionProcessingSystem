using FluentValidation;
using MediatR;
using PagueVeloz.Application.Commands;
using PagueVeloz.Application.Commands.UserCommands;
using PagueVeloz.Application.Services;
using PagueVeloz.Application.Validators;

namespace PagueVeloz.Api.Extensions;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CreateUserCommand).Assembly));

        services.AddValidatorsFromAssemblyContaining<CreateUserCommandValidator>();

        return services;
    }
}
