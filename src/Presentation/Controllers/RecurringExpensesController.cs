using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Presentation.Contracts.Requests;
using Presentation.Contracts.Responses;
using Presentation.Services;

namespace Presentation.Controllers;

[Authorize]
[Route("api/v1/households/{householdId:guid}/recurring-expenses")]
public sealed class RecurringExpensesController(IRecurringExpenseService service) : ApiControllerBase
{
    /// <summary>Lists all recurring expenses visible to household members.</summary>
    [HttpGet(Name = "ListRecurringExpenses")]
    [ProducesResponseType(typeof(IReadOnlyList<RecurringExpenseResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IReadOnlyList<RecurringExpenseResponse>> List(
        Guid householdId, CancellationToken cancellationToken) =>
        service.ListAsync(CurrentUserId, householdId, cancellationToken);

    /// <summary>Gets a recurring expense visible to household members.</summary>
    [HttpGet("{recurringExpenseId:guid}", Name = "GetRecurringExpense")]
    [ProducesResponseType(typeof(RecurringExpenseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<RecurringExpenseResponse> Get(
        Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken) =>
        service.GetAsync(CurrentUserId, householdId, recurringExpenseId, cancellationToken);

    /// <summary>Creates a recurring expense as a household manager.</summary>
    [HttpPost(Name = "CreateRecurringExpense")]
    [ProducesResponseType(typeof(RecurringExpenseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RecurringExpenseResponse>> Create(
        Guid householdId, SaveRecurringExpenseRequest request, CancellationToken cancellationToken)
    {
        var recurringExpense = await service.CreateAsync(CurrentUserId, householdId, request, cancellationToken);
        return CreatedAtRoute("GetRecurringExpense",
            new { householdId, recurringExpenseId = recurringExpense.Id }, recurringExpense);
    }

    /// <summary>Updates future occurrences as a household manager.</summary>
    [HttpPut("{recurringExpenseId:guid}", Name = "UpdateRecurringExpense")]
    [ProducesResponseType(typeof(RecurringExpenseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<RecurringExpenseResponse> Update(
        Guid householdId, Guid recurringExpenseId, SaveRecurringExpenseRequest request,
        CancellationToken cancellationToken) =>
        service.UpdateAsync(CurrentUserId, householdId, recurringExpenseId, request, cancellationToken);

    /// <summary>Pauses future generation as a household manager.</summary>
    [HttpPost("{recurringExpenseId:guid}/pause", Name = "PauseRecurringExpense")]
    [ProducesResponseType(typeof(RecurringExpenseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<RecurringExpenseResponse> Pause(
        Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken) =>
        service.PauseAsync(CurrentUserId, householdId, recurringExpenseId, cancellationToken);

    /// <summary>Resumes generation as a household manager.</summary>
    [HttpPost("{recurringExpenseId:guid}/resume", Name = "ResumeRecurringExpense")]
    [ProducesResponseType(typeof(RecurringExpenseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<RecurringExpenseResponse> Resume(
        Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken) =>
        service.ResumeAsync(CurrentUserId, householdId, recurringExpenseId, cancellationToken);

    /// <summary>Finishes a schedule permanently as a household manager.</summary>
    [HttpPost("{recurringExpenseId:guid}/finish", Name = "FinishRecurringExpense")]
    [ProducesResponseType(typeof(RecurringExpenseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<RecurringExpenseResponse> Finish(
        Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken) =>
        service.FinishAsync(CurrentUserId, householdId, recurringExpenseId, cancellationToken);
}
