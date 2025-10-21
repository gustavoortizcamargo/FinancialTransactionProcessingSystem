using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PagueVeloz.Application.Commands;
using PagueVeloz.Application.DTOs;
using PagueVeloz.Application.Queries.AccountQueries;
using Serilog;

namespace PagueVeloz.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class AccountsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<AccountsController> _logger;

    public AccountsController(IMediator mediator, ILogger<AccountsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Cria uma nova conta
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateAccount([FromBody] CreateAccountRequest request, CancellationToken cancellationToken)
    {
        Log.Information("Criando conta {AccountId} para cliente {CustomerId}", request.AccountId, request.CustomerId);

        var command = new CreateAccountCommand(
            request.AccountId,
            request.CustomerId,
            request.CreditLimit,
            request.Currency
        );

        var result = await _mediator.Send(command, cancellationToken);

        return CreatedAtAction(nameof(GetAccountById), new { accountId = result.AccountId }, result);
    }

    /// <summary>
    /// Processa uma operação financeira 
    /// </summary>
    [HttpPost("operations")]
    [ProducesResponseType(typeof(FinancialOperationResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ProcessOperation([FromBody] FinancialOperationRequest request, CancellationToken cancellationToken)
    {
        Log.Information(
            "Processando operação {Operation} para conta {AccountId}, referência {ReferenceId}",
            request.Operation,
            request.AccountId,
            request.ReferenceId
        );

        var command = new ProcessFinancialOperationCommand(request);
        var result = await _mediator.Send(command, cancellationToken);

        if (result.Status == "failed")
        {
            Log.Warning(
                "Operação {Operation} falhou para conta {AccountId}: {ErrorMessage}",
                request.Operation,
                request.AccountId,
                result.ErrorMessage
            );
            
            
            return Ok(result);
        }

        Log.Information(
            "Operação {Operation} processada com sucesso para conta {AccountId}. Transação: {TransactionId}",
            request.Operation,
            request.AccountId,
            result.TransactionId
        );

        return Ok(result);
    }

    /// <summary>
    /// Busca uma conta por ID
    /// </summary>
    [HttpGet("{accountId}")]
    [ProducesResponseType(typeof(AccountResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAccountById(string accountId, CancellationToken cancellationToken)
    {
        var query = new GetAccountByIdQuery(accountId);
        var result = await _mediator.Send(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Processa múltiplas operações em lote
    /// </summary>
    [HttpPost("operations/batch")]
    [ProducesResponseType(typeof(List<FinancialOperationResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ProcessBatchOperations(
        [FromBody] List<FinancialOperationRequest> requests,
        CancellationToken cancellationToken)
    {
        Log.Information("Processando lote de {Count} operações", requests.Count);

        var results = new List<FinancialOperationResponse>();

        foreach (var request in requests)
        {
            try
            {
                var command = new ProcessFinancialOperationCommand(request);
                var result = await _mediator.Send(command, cancellationToken);
                results.Add(result);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Erro ao processar operação {Operation} para conta {AccountId}", 
                    request.Operation, request.AccountId);
                
                results.Add(new FinancialOperationResponse
                {
                    TransactionId = Guid.NewGuid().ToString(),
                    Status = "failed",
                    ErrorMessage = ex.Message,
                    Timestamp = DateTime.UtcNow
                });
            }
        }

        return Ok(results);
    }
}
