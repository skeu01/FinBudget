using Presentation.Contracts.Requests;
using Presentation.Contracts.Responses;

namespace Presentation.Services;

public interface IRecurringExpenseService
{
    Task<IReadOnlyList<RecurringExpenseResponse>> ListAsync(Guid userId, Guid householdId, CancellationToken cancellationToken);
    Task<RecurringExpenseResponse> GetAsync(Guid userId, Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken);
    Task<RecurringExpenseResponse> CreateAsync(Guid userId, Guid householdId, SaveRecurringExpenseRequest request, CancellationToken cancellationToken);
    Task<RecurringExpenseResponse> UpdateAsync(Guid userId, Guid householdId, Guid recurringExpenseId, SaveRecurringExpenseRequest request, CancellationToken cancellationToken);
    Task<RecurringExpenseResponse> PauseAsync(Guid userId, Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken);
    Task<RecurringExpenseResponse> ResumeAsync(Guid userId, Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken);
    Task<RecurringExpenseResponse> FinishAsync(Guid userId, Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken);
}
