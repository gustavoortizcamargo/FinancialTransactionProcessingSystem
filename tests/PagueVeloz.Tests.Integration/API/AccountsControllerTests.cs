using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PagueVeloz.Application.DTOs;
using PagueVeloz.Infrastructure.Data;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace PagueVeloz.Tests.Integration.API;

public class AccountsControllerTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;
    private string? _authToken;
    private Guid _userId;

    public AccountsControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    public async ValueTask InitializeAsync()
    {
        var registerRequest = new
        {
            name = "Test User",
            email = $"test_{Guid.NewGuid()}@example.com",
            password = "Test@123"
        };

        var registerResponse = await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
        registerResponse.EnsureSuccessStatusCode();
        var registerData = await registerResponse.Content.ReadFromJsonAsync<JsonElement>();
        _userId = registerData.GetProperty("user").GetProperty("id").GetGuid();

        var loginRequest = new
        {
            email = registerRequest.email,
            password = registerRequest.password
        };

        var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        loginResponse.EnsureSuccessStatusCode();
        var loginData = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        _authToken = loginData.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _authToken);
    }

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task CreateAccount_ShouldReturnSuccess_WhenValidRequest()
    {
        var request = new CreateAccountRequest
        {
            AccountId = $"ACC-{Guid.NewGuid()}",
            CustomerId = _userId,
            CreditLimit = 50000,
            Currency = "BRL"
        };

        var response = await _client.PostAsJsonAsync("/api/accounts", request);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new Exception($"CreateAccount failed with status {response.StatusCode}. Error: {errorContent}");
        }
        
        response.EnsureSuccessStatusCode();
        var account = await response.Content.ReadFromJsonAsync<AccountResponse>();
        
        Assert.NotNull(account);
        Assert.Equal(request.AccountId, account.AccountId);
        Assert.Equal(0, account.Balance);
        Assert.Equal(50000, account.CreditLimit);
        Assert.Equal("Active", account.Status);
    }

    [Fact]
    public async Task CreateAccount_ShouldReturnBadRequest_WhenAccountIdAlreadyExists()
    {
        var accountId = $"ACC-{Guid.NewGuid()}";
        var request = new CreateAccountRequest
        {
            AccountId = accountId,
            CustomerId = _userId,
            CreditLimit = 50000,
            Currency = "BRL"
        };

        await _client.PostAsJsonAsync("/api/accounts", request);

        var response = await _client.PostAsJsonAsync("/api/accounts", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ProcessOperation_Credit_ShouldIncreaseBalance()
    {
        var accountId = await CreateTestAccount();
        
        var request = new FinancialOperationRequest
        {
            Operation = "credit",
            AccountId = accountId,
            Amount = 100000,
            Currency = "BRL",
            ReferenceId = $"TXN-{Guid.NewGuid()}",
            Metadata = new Dictionary<string, object> { { "description", "Test credit" } }
        };

        var response = await _client.PostAsJsonAsync("/api/accounts/operations", request);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<FinancialOperationResponse>();
        
        Assert.NotNull(result);
        Assert.Equal("success", result.Status);
        Assert.Equal(100000, result.Balance);
        Assert.Equal(0, result.ReservedBalance);
        Assert.Equal(150000, result.AvailableBalance);
    }

    [Fact]
    public async Task ProcessOperation_Debit_ShouldDecreaseBalance()
    {
        var accountId = await CreateTestAccount();
        
        await ProcessCredit(accountId, 100000);

        var request = new FinancialOperationRequest
        {
            Operation = "debit",
            AccountId = accountId,
            Amount = 20000,
            Currency = "BRL",
            ReferenceId = $"TXN-{Guid.NewGuid()}"
        };

        var response = await _client.PostAsJsonAsync("/api/accounts/operations", request);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<FinancialOperationResponse>();
        
        Assert.NotNull(result);
        Assert.Equal("success", result.Status);
        Assert.Equal(80000, result.Balance);
    }

    [Fact]
    public async Task ProcessOperation_Debit_ShouldFail_WhenInsufficientBalance()
    {
        var accountId = await CreateTestAccount();
        await ProcessCredit(accountId, 50000);

        var request = new FinancialOperationRequest
        {
            Operation = "debit",
            AccountId = accountId,
            Amount = 200000,
            Currency = "BRL",
            ReferenceId = $"TXN-{Guid.NewGuid()}"
        };

        var response = await _client.PostAsJsonAsync("/api/accounts/operations", request);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<FinancialOperationResponse>();
        
        Assert.NotNull(result);
        Assert.Equal("failed", result.Status);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("insuficiente", result.ErrorMessage.ToLower());
    }

    [Fact]
    public async Task ProcessOperation_ReserveAndCapture_ShouldWorkCorrectly()
    {
        var accountId = await CreateTestAccount();
        await ProcessCredit(accountId, 100000);

        var reserveRequest = new FinancialOperationRequest
        {
            Operation = "reserve",
            AccountId = accountId,
            Amount = 30000,
            Currency = "BRL",
            ReferenceId = $"TXN-{Guid.NewGuid()}"
        };

        var reserveResponse = await _client.PostAsJsonAsync("/api/accounts/operations", reserveRequest);
        reserveResponse.EnsureSuccessStatusCode();
        var reserveResult = await reserveResponse.Content.ReadFromJsonAsync<FinancialOperationResponse>();
        
        Assert.Equal("success", reserveResult!.Status);
        Assert.Equal(100000, reserveResult.Balance);
        Assert.Equal(30000, reserveResult.ReservedBalance);

        var captureRequest = new FinancialOperationRequest
        {
            Operation = "capture",
            AccountId = accountId,
            Amount = 30000,
            Currency = "BRL",
            ReferenceId = $"TXN-{Guid.NewGuid()}"
        };

        var captureResponse = await _client.PostAsJsonAsync("/api/accounts/operations", captureRequest);

        captureResponse.EnsureSuccessStatusCode();
        var captureResult = await captureResponse.Content.ReadFromJsonAsync<FinancialOperationResponse>();
        
        Assert.NotNull(captureResult);
        Assert.Equal("success", captureResult.Status);
        Assert.Equal(70000, captureResult.Balance);
        Assert.Equal(0, captureResult.ReservedBalance);
    }

    [Fact]
    public async Task ProcessOperation_Idempotency_ShouldReturnSameResult()
    {
        var accountId = await CreateTestAccount();
        var referenceId = $"TXN-{Guid.NewGuid()}";
        
        var request = new FinancialOperationRequest
        {
            Operation = "credit",
            AccountId = accountId,
            Amount = 100000,
            Currency = "BRL",
            ReferenceId = referenceId
        };

        var response1 = await _client.PostAsJsonAsync("/api/accounts/operations", request);
        var result1 = await response1.Content.ReadFromJsonAsync<FinancialOperationResponse>();

        var response2 = await _client.PostAsJsonAsync("/api/accounts/operations", request);
        var result2 = await response2.Content.ReadFromJsonAsync<FinancialOperationResponse>();

        Assert.NotNull(result1);
        Assert.NotNull(result2);
        Assert.Equal(result1.Balance, result2.Balance);
        Assert.Equal(result1.TransactionId, result2.TransactionId);
    }

    [Fact]
    public async Task ProcessOperation_Transfer_ShouldTransferBetweenAccounts()
    {
        var account1 = await CreateTestAccount();
        var account2 = await CreateTestAccount();
        
        await ProcessCredit(account1, 100000);

        var request = new FinancialOperationRequest
        {
            Operation = "transfer",
            AccountId = account1,
            TargetAccountId = account2,
            Amount = 50000,
            Currency = "BRL",
            ReferenceId = $"TXN-{Guid.NewGuid()}"
        };

        var response = await _client.PostAsJsonAsync("/api/accounts/operations", request);

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<FinancialOperationResponse>();
        
        Assert.NotNull(result);
        Assert.Equal("success", result.Status);
        Assert.Equal(50000, result.Balance);
    }

    [Fact]
    public async Task ProcessOperation_Batch_ShouldProcessMultipleOperations()
    {
        var accountId = await CreateTestAccount();
        
        var requests = new List<FinancialOperationRequest>
        {
            new() {
                Operation = "credit",
                AccountId = accountId,
                Amount = 100000,
                Currency = "BRL",
                ReferenceId = $"TXN-{Guid.NewGuid()}"
            },
            new() {
                Operation = "debit",
                AccountId = accountId,
                Amount = 20000,
                Currency = "BRL",
                ReferenceId = $"TXN-{Guid.NewGuid()}"
            }
        };

        var response = await _client.PostAsJsonAsync("/api/accounts/operations/batch", requests);

        response.EnsureSuccessStatusCode();
        var results = await response.Content.ReadFromJsonAsync<List<FinancialOperationResponse>>();
        
        Assert.NotNull(results);
        Assert.Equal(2, results.Count);
        Assert.All(results, r => Assert.Equal("success", r.Status));
        Assert.Equal(80000, results[1].Balance); 
    }

    private async Task<string> CreateTestAccount()
    {
        var accountId = $"ACC-{Guid.NewGuid()}";
        var request = new CreateAccountRequest
        {
            AccountId = accountId,
            CustomerId = _userId,
            CreditLimit = 50000, 
            Currency = "BRL"
        };

        var response = await _client.PostAsJsonAsync("/api/accounts", request);
        response.EnsureSuccessStatusCode();
        
        return accountId;
    }

    private async Task ProcessCredit(string accountId, long amount)
    {
        var request = new FinancialOperationRequest
        {
            Operation = "credit",
            AccountId = accountId,
            Amount = amount,
            Currency = "BRL",
            ReferenceId = $"TXN-{Guid.NewGuid()}"
        };

        var response = await _client.PostAsJsonAsync("/api/accounts/operations", request);
        response.EnsureSuccessStatusCode();
    }
}
