using FluentValidation;
using PagueVeloz.Domain.Exceptions;
using Serilog;
using System.Net;
using System.Text.Json;

namespace PagueVeloz.Api.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";
        object response;
        
        switch (exception)
        {
            case ValidationException validationEx:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response = new
                {
                    error = new
                    {
                        message = "Erro de validação",
                        type = "ValidationError",
                        timestamp = DateTime.UtcNow,
                        traceId = context.TraceIdentifier,
                        details = validationEx.Errors.Select(e => new
                        {
                            field = e.PropertyName,
                            message = e.ErrorMessage
                        })
                    }
                };
                _logger.LogWarning(validationEx, "Erro de validação: {Message}", validationEx.Message);
                break;

            case UserNotFoundException userNotFoundEx:
                context.Response.StatusCode = (int)HttpStatusCode.NotFound;
                response = CreateErrorResponse("Usuário não encontrado", userNotFoundEx.GetType().Name, context.TraceIdentifier, userNotFoundEx.Message);
                _logger.LogWarning(userNotFoundEx, "Usuário não encontrado: {Message}", userNotFoundEx.Message);
                break;

            case TransactionNotFoundException transactionNotFoundEx:
                context.Response.StatusCode = (int)HttpStatusCode.NotFound;
                response = CreateErrorResponse("Transação não encontrada", transactionNotFoundEx.GetType().Name, context.TraceIdentifier, transactionNotFoundEx.Message);
                _logger.LogWarning(transactionNotFoundEx, "Transação não encontrada: {Message}", transactionNotFoundEx.Message);
                break;

            case DuplicateEmailException duplicateEmailEx:
                context.Response.StatusCode = (int)HttpStatusCode.Conflict;
                response = CreateErrorResponse("Email já está em uso", duplicateEmailEx.GetType().Name, context.TraceIdentifier, duplicateEmailEx.Message);
                _logger.LogWarning(duplicateEmailEx, "Email duplicado: {Message}", duplicateEmailEx.Message);
                break;

            case InsufficientBalanceException insufficientBalanceEx:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response = CreateErrorResponse("Saldo insuficiente", insufficientBalanceEx.GetType().Name, context.TraceIdentifier, insufficientBalanceEx.Message);
                _logger.LogWarning(insufficientBalanceEx, "Saldo insuficiente: {Message}", insufficientBalanceEx.Message);
                break;

            case DomainException domainEx:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response = CreateErrorResponse("Erro de domínio", domainEx.GetType().Name, context.TraceIdentifier, domainEx.Message);
                _logger.LogWarning(domainEx, "Erro de domínio: {Message}", domainEx.Message);
                break;

            case UnauthorizedAccessException unauthorizedEx:
                context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
                response = CreateErrorResponse("Acesso não autorizado", unauthorizedEx.GetType().Name, context.TraceIdentifier, unauthorizedEx.Message);
                _logger.LogWarning(unauthorizedEx, "Acesso não autorizado: {Message}", unauthorizedEx.Message);
                break;

            case ArgumentNullException argNullEx:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response = CreateErrorResponse("Argumento obrigatório não fornecido", argNullEx.GetType().Name, context.TraceIdentifier, argNullEx.Message);
                _logger.LogWarning(argNullEx, "Argumento nulo: {Message}", argNullEx.Message);
                break;

            case ArgumentException argEx:
                context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
                response = CreateErrorResponse("Argumento inválido", argEx.GetType().Name, context.TraceIdentifier, argEx.Message);
                _logger.LogWarning(argEx, "Argumento inválido: {Message}", argEx.Message);
                break;

            default:
                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                response = CreateErrorResponse("Erro interno do servidor", "InternalServerError", context.TraceIdentifier, "Ocorreu um erro inesperado");
                _logger.LogError(exception, "Erro interno não tratado: {Message}", exception.Message);
                break;
        }

        var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(jsonResponse);
    }

    private static object CreateErrorResponse(string message, string type, string traceId, string detail)
    {
        return new
        {
            error = new
            {
                message,
                type,
                detail,
                timestamp = DateTime.UtcNow,
                traceId
            }
        };
    }
}