using MediatR;
using Microsoft.Extensions.Logging;
using Moq;
using PagueVeloz.Api.Controllers;
using PagueVeloz.Application.DTOs;
using PagueVeloz.Application.Queries.UserQueries;
using PagueVeloz.Domain.Exceptions;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace PagueVeloz.Tests.Unit.Handlers;

public class UserQueryHandlersTests
{
    private readonly Mock<IMediator> _mediatorMock;
    private readonly Mock<ILogger<UsersController>> _loggerMock;
    private readonly UsersController _controller;

    public UserQueryHandlersTests()
    {
        _mediatorMock = new Mock<IMediator>();
        _loggerMock = new Mock<ILogger<UsersController>>();
        _controller = new UsersController(_mediatorMock.Object, _loggerMock.Object);

        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())
        }, "mock"));

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };
    }

    [Fact]
    public async Task GetProfile_ShouldReturnUserDto_WhenUserExists()
    {
        var userId = Guid.NewGuid();
        var expectedUser = new UserDto(
            userId,
            "João Silva",
            "joao@example.com",
            1000.00m,
            true,
            DateTime.UtcNow,
            DateTime.UtcNow
        );

        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        }, "mock"));

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<GetUserByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedUser);

        var result = await _controller.GetProfile(CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnedUser = Assert.IsType<UserDto>(okResult.Value);
        Assert.Equal(expectedUser.Id, returnedUser.Id);
        Assert.Equal(expectedUser.Name, returnedUser.Name);
        Assert.Equal(expectedUser.Email, returnedUser.Email);
    }

    [Fact]
    public async Task GetBalance_ShouldReturnBalance_WhenUserExists()
    {
        var userId = Guid.NewGuid();
        var expectedBalance = 1500.50m;

        var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString())
        }, "mock"));

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = user }
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<GetUserBalanceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedBalance);

        var result = await _controller.GetBalance(CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.NotNull(okResult.Value);
        var prop = okResult.Value!.GetType().GetProperty("balance");
        Assert.NotNull(prop);
        var balanceValue = (decimal)prop!.GetValue(okResult.Value)!;
        Assert.Equal(expectedBalance, balanceValue);
    }

    [Fact]
    public async Task GetUsers_ShouldReturnPaginatedList_WhenCalled()
    {
        var expectedUsers = new List<UserDto>
        {
            new UserDto(
                Guid.NewGuid(),
                "João Silva",
                "joao@example.com",
                1000.00m,
                true,
                DateTime.UtcNow,
                DateTime.UtcNow
            ),
            new UserDto(
                Guid.NewGuid(),
                "Maria Santos",
                "maria@example.com",
                2000.00m,
                true,
                DateTime.UtcNow,
                DateTime.UtcNow
            )
        };

        _mediatorMock
            .Setup(m => m.Send(It.IsAny<GetUsersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedUsers);

        var result = await _controller.GetUsers(1, 10, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result);
        var returnedUsers = Assert.IsAssignableFrom<IEnumerable<UserDto>>(okResult.Value);
        Assert.Equal(2, returnedUsers.Count());
        Assert.Equal(expectedUsers[0].Name, returnedUsers.First().Name);
        Assert.Equal(expectedUsers[1].Name, returnedUsers.Last().Name);
    }
}
