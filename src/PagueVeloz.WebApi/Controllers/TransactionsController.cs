using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PagueVeloz.Application.Commands.TransactionCommands;
using PagueVeloz.Application.DTOs;
using PagueVeloz.Application.Queries.TransactionQueries;
using System.Security.Claims;

namespace PagueVeloz.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[Produces("application/json")]
public class TransactionsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<TransactionsController> _logger;

    public TransactionsController(IMediator mediator, ILogger<TransactionsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }

    /// <summary>
    /// Cria uma nova transaÃ§Ã£o
    /// </summary>
    /// <param name="command">Dados da transaÃ§Ã£o</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>Dados da transaÃ§Ã£o criada</returns>
    [HttpPost]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateTransaction(
        [FromBody] CreateTransactionCommand command,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (userId == Guid.Empty)
            {
                return Unauthorized("UsuÃ¡rio nÃ£o identificado");
            }

            if (command.SenderId == Guid.Empty)
            {
                command = command with { SenderId = userId };
            }

            _logger.LogInformation("Criando transação para usuário: {SenderId}, Valor: {Amount}", 
                command.SenderId, command.Amount);
            
            var result = await _mediator.Send(command, cancellationToken);
            
            _logger.LogInformation("Transação criada com sucesso: {TransactionId}", result.Id);
            
            return CreatedAtAction(
                nameof(GetTransaction),
                new { id = result.Id },
                result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao criar transação para usuário: {SenderId}", command.SenderId);
            throw;
        }
    }

    /// <summary>
    /// Obtém uma transação específica
    /// </summary>
    /// <param name="id">ID da transação</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>Dados da transação</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetTransaction(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = GetCurrentUserId();
            var query = new GetTransactionByIdQuery(id, userId);
            var result = await _mediator.Send(query, cancellationToken);
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao buscar transaÃ§Ã£o: {TransactionId}", id);
            throw;
        }
    }

    /// <summary>
    /// Lista todas as transações do usuário
    /// </summary>
    /// <param name="pageNumber">Número da página</param>
    /// <param name="pageSize">Tamanho da página</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>Lista paginada de transações</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<TransactionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetTransactions(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = GetCurrentUserId();
            var query = new GetUserTransactionsQuery(userId, pageNumber, pageSize);
            var result = await _mediator.Send(query, cancellationToken);
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao buscar transações do usuário: {UserId}", GetCurrentUserId());
            throw;
        }
    }

    /// <summary>
    /// Atualiza uma transação existente
    /// </summary>
    /// <param name="id">ID da transação</param>
    /// <param name="command">Dados para atualização</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>Dados da transaÃ§Ã£o atualizada</returns>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TransactionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateTransaction(
        [FromRoute] Guid id,
        [FromBody] UpdateTransactionCommand command,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = GetCurrentUserId();
            
            if (command.Id != id)
            {
                return BadRequest("ID da rota não confere com o ID do corpo da requisição");
            }

            // Garantir que o usuário pode apenas atualizar suas próprias transações
            command = command with { UserId = userId };

            _logger.LogInformation("Atualizando transação: {TransactionId} para usuário: {UserId}", 
                id, userId);
            
            var result = await _mediator.Send(command, cancellationToken);
            
            _logger.LogInformation("Transação atualizada com sucesso: {TransactionId}", id);
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao atualizar transação: {TransactionId}", id);
            throw;
        }
    }

    /// <summary>
    /// Remove uma transação
    /// </summary>
    /// <param name="id">ID da transação</param>
    /// <param name="cancellationToken">Token de cancelamento</param>
    /// <returns>Confirmação da remoção</returns>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DeleteTransaction(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = GetCurrentUserId();
            var command = new DeleteTransactionCommand(id, userId);

            _logger.LogInformation("Removendo transação: {TransactionId} para usuário: {UserId}",   
                id, userId);
            
            await _mediator.Send(command, cancellationToken);
            _logger.LogInformation("Transação removida com sucesso: {TransactionId}", id);

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao remover transação: {TransactionId}", id);
            throw;
        }
    }
}
