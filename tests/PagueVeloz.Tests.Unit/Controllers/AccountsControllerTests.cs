using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PagueVeloz.Api.Controllers;
using PagueVeloz.Application.Commands;
using PagueVeloz.Application.DTOs;
using PagueVeloz.Application.Queries.AccountQueries;
using PagueVeloz.Domain.Exceptions;
using Xunit;

namespace PagueVeloz.Tests.Unit.Controllers;

public class AccountsControllerTests
{
    private readonly Mock<IMediator> _mediatorMock;
    private readonly Mock<ILogger<AccountsController>> _loggerMock;
    private readonly AccountsController _controller;

    public AccountsControllerTests()
    {
        _mediatorMock = new Mock<IMediator>();
        _loggerMock = new Mock<ILogger<AccountsController>>();
        _controller = new AccountsController(_mediatorMock.Object, _loggerMock.Object);
        
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    #region CreateAccount Tests

    [Fact]
    public async Task CreateAccount_ShouldReturnCreatedAtAction_WhenAccountIsCreated()
    {
        var request = new CreateAccountRequest
        {
            AccountId = "ACC-001",
            CustomerId = Guid.NewGuid(),
            CreditLimit = 50000,
            Currency = "BRL"
        };

        var expectedResponse = new AccountResponse
        {
            Id = Guid.NewGuid(),
            AccountId = "ACC-001",
            CustomerId = request.CustomerId,
            Balance = 0,
            ReservedBalance = 0,
            AvailableBalance = 50000,
            CreditLimit = 50000,
            Currency = "BRL",
            Status = "Active",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<CreateAccountCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.CreateAccount(request, CancellationToken.None);

        var createdAtActionResult = Assert.IsType<CreatedAtActionResult>(result);

        Assert.Equal(nameof(AccountsController.GetAccountById), createdAtActionResult.ActionName);
        
        var returnValue = Assert.IsType<AccountResponse>(createdAtActionResult.Value);
        Assert.Equal("ACC-001", returnValue.AccountId);
        Assert.Equal(0, returnValue.Balance);
        
        _mediatorMock.Verify(
            m => m.Send(It.Is<CreateAccountCommand>(c => 
                c.AccountId == "ACC-001" && 
                c.CustomerId == request.CustomerId), 
                It.IsAny<CancellationToken>()), 
            Times.Once);
    }

    [Fact]
    public async Task CreateAccount_ShouldThrowException_WhenAccountAlreadyExists()
    {
        var request = new CreateAccountRequest
        {
            AccountId = "ACC-DUPLICATE",
            CustomerId = Guid.NewGuid(),
            CreditLimit = 50000,
            Currency = "BRL"
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<CreateAccountCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DomainException("Conta com ID ACC-DUPLICATE já existe"));

        await Assert.ThrowsAsync<DomainException>(() => 
            _controller.CreateAccount(request, CancellationToken.None));
    }

    #endregion

    #region ProcessOperation Tests

    [Fact]
    public async Task ProcessOperation_Credit_ShouldReturnOk_WhenOperationSucceeds()
    {
        var request = new FinancialOperationRequest
        {
            Operation = "credit",
            AccountId = "ACC-001",
            Amount = 500000,
            Currency = "BRL",
            ReferenceId = "REF-001"
        };

        var expectedResponse = new FinancialOperationResponse
        {
            TransactionId = Guid.NewGuid().ToString(),
            Status = "success",
            Balance = 500000,
            ReservedBalance = 0,
            AvailableBalance = 550000,
            Timestamp = DateTime.UtcNow
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.ProcessOperation(request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnValue = Assert.IsType<FinancialOperationResponse>(okResult.Value);
        
        Assert.Equal("success", returnValue.Status);
        Assert.Equal(500000, returnValue.Balance);
        Assert.Null(returnValue.ErrorMessage);
        
        _mediatorMock.Verify(
            m => m.Send(It.Is<ProcessFinancialOperationCommand>(c => 
                c.Request.Operation == "credit" && 
                c.Request.AccountId == "ACC-001"), 
                It.IsAny<CancellationToken>()), 
            Times.Once);
    }

    [Fact]
    public async Task ProcessOperation_Debit_ShouldReturnOk_WhenOperationSucceeds()
    {
        var request = new FinancialOperationRequest
        {
            Operation = "debit",
            AccountId = "ACC-001",
            Amount = 100000,
            Currency = "BRL",
            ReferenceId = "REF-002"
        };

        var expectedResponse = new FinancialOperationResponse
        {
            TransactionId = Guid.NewGuid().ToString(),
            Status = "success",
            Balance = 400000,
            ReservedBalance = 0,
            AvailableBalance = 450000,
            Timestamp = DateTime.UtcNow
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.ProcessOperation(request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnValue = Assert.IsType<FinancialOperationResponse>(okResult.Value);
        
        Assert.Equal("success", returnValue.Status);
        Assert.Equal(400000, returnValue.Balance);
    }

    [Fact]
    public async Task ProcessOperation_ShouldReturnOk_WhenOperationFails()
    {
        var request = new FinancialOperationRequest
        {
            Operation = "debit",
            AccountId = "ACC-001",
            Amount = 999999999,
            Currency = "BRL",
            ReferenceId = "REF-003"
        };

        var failedResponse = new FinancialOperationResponse
        {
            TransactionId = Guid.NewGuid().ToString(),
            Status = "failed",
            Balance = 100000,
            ErrorMessage = "Saldo insuficiente",
            Timestamp = DateTime.UtcNow
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(failedResponse);

        var result = await _controller.ProcessOperation(request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnValue = Assert.IsType<FinancialOperationResponse>(okResult.Value);
        Assert.Equal("failed", returnValue.Status);
        Assert.Contains("Saldo insuficiente", returnValue.ErrorMessage);
        
        _mediatorMock.Verify(
            m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()), 
            Times.Once);
    }

    [Fact]
    public async Task ProcessOperation_Reserve_ShouldReturnOk_WhenOperationSucceeds()
    {
        var request = new FinancialOperationRequest
        {
            Operation = "reserve",
            AccountId = "ACC-001",
            Amount = 50000,
            Currency = "BRL",
            ReferenceId = "REF-RESERVE-001"
        };

        var expectedResponse = new FinancialOperationResponse
        {
            TransactionId = Guid.NewGuid().ToString(),
            Status = "success",
            Balance = 500000,
            ReservedBalance = 50000,
            AvailableBalance = 500000,
            Timestamp = DateTime.UtcNow
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.ProcessOperation(request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnValue = Assert.IsType<FinancialOperationResponse>(okResult.Value);
        
        Assert.Equal("success", returnValue.Status);
        Assert.Equal(50000, returnValue.ReservedBalance);
    }

    [Fact]
    public async Task ProcessOperation_Capture_ShouldReturnOk_WhenOperationSucceeds()
    {
        var request = new FinancialOperationRequest
        {
            Operation = "capture",
            AccountId = "ACC-001",
            Amount = 50000,
            Currency = "BRL",
            ReferenceId = "REF-CAPTURE-001"
        };

        var expectedResponse = new FinancialOperationResponse
        {
            TransactionId = Guid.NewGuid().ToString(),
            Status = "success",
            Balance = 450000,
            ReservedBalance = 0,
            AvailableBalance = 450000,
            Timestamp = DateTime.UtcNow
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.ProcessOperation(request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnValue = Assert.IsType<FinancialOperationResponse>(okResult.Value);
        
        Assert.Equal("success", returnValue.Status);
        Assert.Equal(0, returnValue.ReservedBalance);
    }

    [Fact]
    public async Task ProcessOperation_Transfer_ShouldReturnOk_WhenOperationSucceeds()
    {
        var request = new FinancialOperationRequest
        {
            Operation = "transfer",
            AccountId = "ACC-001",
            TargetAccountId = "ACC-002",
            Amount = 100000,
            Currency = "BRL",
            ReferenceId = "REF-TRANSFER-001"
        };

        var expectedResponse = new FinancialOperationResponse
        {
            TransactionId = Guid.NewGuid().ToString(),
            Status = "success",
            Balance = 400000,
            ReservedBalance = 0,
            AvailableBalance = 450000,
            Timestamp = DateTime.UtcNow
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.ProcessOperation(request, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnValue = Assert.IsType<FinancialOperationResponse>(okResult.Value);
        
        Assert.Equal("success", returnValue.Status);
    }

    #endregion

    #region GetAccountById Tests

    [Fact]
    public async Task GetAccountById_ShouldReturnOk_WhenAccountExists()
    {
        var accountId = "ACC-001";
        var expectedResponse = new AccountResponse
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            CustomerId = Guid.NewGuid(),
            Balance = 500000,
            ReservedBalance = 0,
            AvailableBalance = 550000,
            CreditLimit = 50000,
            Currency = "BRL",
            Status = "Active",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<GetAccountByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var result = await _controller.GetAccountById(accountId, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnValue = Assert.IsType<AccountResponse>(okResult.Value);
        
        Assert.Equal(accountId, returnValue.AccountId);
        Assert.Equal(500000, returnValue.Balance);
        
        _mediatorMock.Verify(
            m => m.Send(It.Is<GetAccountByIdQuery>(q => q.AccountId == accountId), 
                It.IsAny<CancellationToken>()), 
            Times.Once);
    }

    [Fact]
    public async Task GetAccountById_ShouldThrowException_WhenAccountDoesNotExist()
    {
        var accountId = "ACC-NOT-FOUND";

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<GetAccountByIdQuery>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DomainException($"Conta {accountId} não encontrada"));

        await Assert.ThrowsAsync<DomainException>(() => 
            _controller.GetAccountById(accountId, CancellationToken.None));
    }

    #endregion

    #region ProcessBatchOperations Tests

    [Fact]
    public async Task ProcessBatchOperations_ShouldReturnOk_WithAllSuccessResults()
    {
        var requests = new List<FinancialOperationRequest>
        {
            new()
            {
                Operation = "credit",
                AccountId = "ACC-001",
                Amount = 100000,
                Currency = "BRL",
                ReferenceId = "BATCH-1"
            },
            new()
            {
                Operation = "debit",
                AccountId = "ACC-001",
                Amount = 20000,
                Currency = "BRL",
                ReferenceId = "BATCH-2"
            }
        };

        _mediatorMock
            .SetupSequence(m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FinancialOperationResponse
            {
                TransactionId = Guid.NewGuid().ToString(),
                Status = "success",
                Balance = 100000,
                Timestamp = DateTime.UtcNow
            })
            .ReturnsAsync(new FinancialOperationResponse
            {
                TransactionId = Guid.NewGuid().ToString(),
                Status = "success",
                Balance = 80000,
                Timestamp = DateTime.UtcNow
            });

        var result = await _controller.ProcessBatchOperations(requests, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnValue = Assert.IsType<List<FinancialOperationResponse>>(okResult.Value);
        
        Assert.Equal(2, returnValue.Count);
        Assert.All(returnValue, r => Assert.Equal("success", r.Status));
        
        _mediatorMock.Verify(
            m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()), 
            Times.Exactly(2));
    }

    [Fact]
    public async Task ProcessBatchOperations_ShouldContinueProcessing_WhenOneOperationFails()
    {
        var requests = new List<FinancialOperationRequest>
        {
            new()
            {
                Operation = "credit",
                AccountId = "ACC-001",
                Amount = 100000,
                Currency = "BRL",
                ReferenceId = "BATCH-1"
            },
            new()
            {
                Operation = "debit",
                AccountId = "ACC-INVALID",
                Amount = 999999999,
                Currency = "BRL",
                ReferenceId = "BATCH-2"
            }
        };

        _mediatorMock
            .SetupSequence(m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FinancialOperationResponse
            {
                TransactionId = Guid.NewGuid().ToString(),
                Status = "success",
                Balance = 100000,
                Timestamp = DateTime.UtcNow
            })
            .ThrowsAsync(new DomainException("Conta ACC-INVALID não encontrada"));

        var result = await _controller.ProcessBatchOperations(requests, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnValue = Assert.IsType<List<FinancialOperationResponse>>(okResult.Value);
        
        Assert.Equal(2, returnValue.Count);
        Assert.Equal("success", returnValue[0].Status);
        Assert.Equal("failed", returnValue[1].Status);
        Assert.Contains("não encontrada", returnValue[1].ErrorMessage);
    }

    [Fact]
    public async Task ProcessBatchOperations_ShouldReturnOk_WithEmptyList_WhenNoRequests()
    {
        var requests = new List<FinancialOperationRequest>();

        var result = await _controller.ProcessBatchOperations(requests, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnValue = Assert.IsType<List<FinancialOperationResponse>>(okResult.Value);
        
        Assert.Empty(returnValue);
        
        _mediatorMock.Verify(
            m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()), 
            Times.Never);
    }

    #endregion

    #region Idempotency Tests

    [Fact]
    public async Task ProcessOperation_ShouldReturnSameResult_WithSameReferenceId()
    {
        
        var request = new FinancialOperationRequest
        {
            Operation = "credit",
            AccountId = "ACC-001",
            Amount = 100000,
            Currency = "BRL",
            ReferenceId = "IDEMPOTENT-001"
        };

        var expectedResponse = new FinancialOperationResponse
        {
            TransactionId = "SAME-TRANSACTION-ID",
            Status = "success",
            Balance = 100000,
            Timestamp = DateTime.UtcNow
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedResponse);

        var result1 = await _controller.ProcessOperation(request, CancellationToken.None);
        
        var result2 = await _controller.ProcessOperation(request, CancellationToken.None);

        var okResult1 = Assert.IsType<OkObjectResult>(result1);
        var okResult2 = Assert.IsType<OkObjectResult>(result2);
        
        var response1 = Assert.IsType<FinancialOperationResponse>(okResult1.Value);
        var response2 = Assert.IsType<FinancialOperationResponse>(okResult2.Value);
        
        Assert.Equal(response1.TransactionId, response2.TransactionId);
        Assert.Equal(response1.Balance, response2.Balance);
    }

    #endregion

    #region Validation Tests

    [Fact]
    public async Task ProcessOperation_ShouldThrowException_WhenAccountIdIsEmpty()
    {
        
        var request = new FinancialOperationRequest
        {
            Operation = "credit",
            AccountId = "",
            Amount = 100000,
            Currency = "BRL",
            ReferenceId = "REF-001"
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DomainException("AccountId é obrigatório"));

        await Assert.ThrowsAsync<DomainException>(() => 
            _controller.ProcessOperation(request, CancellationToken.None));
    }

    [Fact]
    public async Task ProcessOperation_ShouldThrowException_WhenReferenceIdIsEmpty()
    {
        
        var request = new FinancialOperationRequest
        {
            Operation = "credit",
            AccountId = "ACC-001",
            Amount = 100000,
            Currency = "BRL",
            ReferenceId = ""
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DomainException("ReferenceId é obrigatório"));

        await Assert.ThrowsAsync<DomainException>(() => 
            _controller.ProcessOperation(request, CancellationToken.None));
    }

    [Fact]
    public async Task ProcessOperation_ShouldThrowException_WhenAmountIsZeroOrNegative()
    {
        
        var request = new FinancialOperationRequest
        {
            Operation = "credit",
            AccountId = "ACC-001",
            Amount = 0,
            Currency = "BRL",
            ReferenceId = "REF-001"
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<ProcessFinancialOperationCommand>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DomainException("Amount deve ser maior que zero"));

        await Assert.ThrowsAsync<DomainException>(() => 
            _controller.ProcessOperation(request, CancellationToken.None));
    }

    #endregion
}
