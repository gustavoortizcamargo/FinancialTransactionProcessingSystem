using MediatR;
using Microsoft.AspNetCore.Mvc;
using PagueVeloz.Application.Commands.UserCommands;
using PagueVeloz.Application.DTOs;
using PagueVeloz.Application.Queries.UserQueries;

namespace PagueVeloz.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IMediator mediator, ILogger<AuthController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Registra um novo usuário no sistema
    /// </summary>
    /// <param name="command">Dados do usuário para registro</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>Dados do usuário criado com token de autenticação</returns>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] CreateUserCommand command,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Tentativa de registro para usuário: {Email}", command.Email);
            
            var result = await _mediator.Send(command, cancellationToken);
            
            _logger.LogInformation("Usuário registrado com sucesso: {UserId}", result.User.Id);
            
            return CreatedAtAction(
                nameof(GetProfile),
                new { id = result.User.Id },
                result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao registrar usuário: {Email}", command.Email);
            throw;
        }
    }

    /// <summary>
    /// Autentica um usuário no sistema
    /// </summary>
    /// <param name="command">Credenciais de login</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>Token de autenticação e dados do usuário</returns>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Tentativa de login para usuário: {Email}", command.Email);
            
            var result = await _mediator.Send(command, cancellationToken);
            
            _logger.LogInformation("Login realizado com sucesso para usuário: {Email}", command.Email);
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Tentativa de login falhou para usuário: {Email}", command.Email);
            throw;
        }
    }

    /// <summary>
    /// Obtém o perfil do usuário autenticado
    /// </summary>
    /// <param name="id">ID do usuário</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>Dados do perfil do usuário</returns>
    [HttpGet("profile/{id:guid}")]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetProfile(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = new GetUserByIdQuery(id);
            var result = await _mediator.Send(query, cancellationToken);
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao buscar perfil do usuário: {UserId}", id);
            throw;
        }
    }
}