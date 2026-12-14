using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Presentation.Contracts.Requests;
using Presentation.Contracts.Responses;
using Presentation.Controllers;
using Presentation.Services;
using Xunit;

namespace Backend.Tests.Finance;

public sealed class RecurringExpensesControllerTests
{
    [Fact]
    public async Task Create_ReturnsCreatedRouteAndForwardsRequest()
    {
        var userId = Guid.NewGuid();
        var householdId = Guid.NewGuid();
        var scheduleId = Guid.NewGuid();
        var request = new SaveRecurringExpenseRequest
        {
            CategoryId = Guid.NewGuid(),
            Amount = 45.75m,
            CurrencyCode = "EUR",
            Frequency = "Monthly",
            StartDate = new DateOnly(2026, 1, 31)
        };
        var response = new RecurringExpenseResponse(scheduleId, householdId, request.CategoryId,
            request.Amount, request.CurrencyCode, request.Frequency, request.StartDate, request.StartDate,
            null, "Active", null, null, DateTimeOffset.UtcNow);
        var service = new Mock<IRecurringExpenseService>();
        service.Setup(mock => mock.CreateAsync(userId, householdId, request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        var controller = new RecurringExpensesController(service.Object);
        SetUser(controller, userId);

        var action = await controller.Create(householdId, request, CancellationToken.None);

        var created = action.Result.Should().BeOfType<CreatedAtRouteResult>().Subject;
        created.RouteName.Should().Be("GetRecurringExpense");
        created.RouteValues.Should().Contain("recurringExpenseId", scheduleId);
        service.VerifyAll();
    }

    private static void SetUser(ControllerBase controller, Guid userId) =>
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, userId.ToString())], "test"))
            }
        };
}
