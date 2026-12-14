using Domain.Entities;
using Domain.Enums;
using Domain.ValueObjects;
using Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Presentation.Contracts.Requests;
using Presentation.Contracts.Responses;

namespace Presentation.Services;

public sealed class RecurringExpenseService(FinancialDbContext db) : IRecurringExpenseService
{
    public async Task<IReadOnlyList<RecurringExpenseResponse>> ListAsync(
        Guid userId, Guid householdId, CancellationToken cancellationToken)
    {
        await RequireMemberAsync(userId, householdId, cancellationToken);
        var expenses = await db.RecurringExpenses.AsNoTracking()
            .Where(item => item.HouseholdId == householdId)
            .OrderBy(item => item.NextOccurrenceOn)
            .ThenBy(item => item.CreatedAt)
            .ToListAsync(cancellationToken);
        return expenses.Select(Map).ToList();
    }

    public async Task<RecurringExpenseResponse> GetAsync(
        Guid userId, Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken)
    {
        await RequireMemberAsync(userId, householdId, cancellationToken);
        return Map(await FindRecurringExpenseAsync(householdId, recurringExpenseId, cancellationToken));
    }

    public async Task<RecurringExpenseResponse> CreateAsync(
        Guid userId, Guid householdId, SaveRecurringExpenseRequest request, CancellationToken cancellationToken)
    {
        var member = await RequireManagerAsync(userId, householdId, cancellationToken);
        var household = await FindHouseholdAsync(householdId, cancellationToken);
        var category = await RequireExpenseCategoryAsync(householdId, request.CategoryId, cancellationToken);
        EnsureCurrency(household.Currency, request.CurrencyCode);
        var recurringExpense = new RecurringExpense(
            householdId, category.Id, member.Id, new Money(request.Amount, household.Currency),
            ParseFrequency(request.Frequency), request.StartDate, request.EndDate, request.Description, request.Merchant);
        await db.RecurringExpenses.AddAsync(recurringExpense, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Map(recurringExpense);
    }

    public async Task<RecurringExpenseResponse> UpdateAsync(
        Guid userId, Guid householdId, Guid recurringExpenseId, SaveRecurringExpenseRequest request,
        CancellationToken cancellationToken)
    {
        await RequireManagerAsync(userId, householdId, cancellationToken);
        var recurringExpense = await FindRecurringExpenseAsync(householdId, recurringExpenseId, cancellationToken);
        var household = await FindHouseholdAsync(householdId, cancellationToken);
        var category = await RequireExpenseCategoryAsync(householdId, request.CategoryId, cancellationToken);
        EnsureCurrency(household.Currency, request.CurrencyCode);
        recurringExpense.Revise(category.Id, new Money(request.Amount, household.Currency),
            ParseFrequency(request.Frequency), request.StartDate, request.EndDate, request.Description, request.Merchant);
        await db.SaveChangesAsync(cancellationToken);
        return Map(recurringExpense);
    }

    public Task<RecurringExpenseResponse> PauseAsync(
        Guid userId, Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken) =>
        ChangeStatusAsync(userId, householdId, recurringExpenseId, cancellationToken, item => item.Pause());

    public async Task<RecurringExpenseResponse> ResumeAsync(
        Guid userId, Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken)
    {
        await RequireManagerAsync(userId, householdId, cancellationToken);
        var recurringExpense = await FindRecurringExpenseAsync(householdId, recurringExpenseId, cancellationToken);
        var household = await FindHouseholdAsync(householdId, cancellationToken);
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(household.TimeZone);
        var localToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone).Date);
        recurringExpense.Resume(localToday);
        await db.SaveChangesAsync(cancellationToken);
        return Map(recurringExpense);
    }

    public Task<RecurringExpenseResponse> FinishAsync(
        Guid userId, Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken) =>
        ChangeStatusAsync(userId, householdId, recurringExpenseId, cancellationToken, item => item.Finish());

    private async Task<RecurringExpenseResponse> ChangeStatusAsync(
        Guid userId, Guid householdId, Guid recurringExpenseId, CancellationToken cancellationToken,
        Action<RecurringExpense> change)
    {
        await RequireManagerAsync(userId, householdId, cancellationToken);
        var recurringExpense = await FindRecurringExpenseAsync(householdId, recurringExpenseId, cancellationToken);
        change(recurringExpense);
        await db.SaveChangesAsync(cancellationToken);
        return Map(recurringExpense);
    }

    private async Task<HouseholdMember> RequireMemberAsync(Guid userId, Guid householdId, CancellationToken ct)
    {
        var member = await db.HouseholdMembers.SingleOrDefaultAsync(
            item => item.HouseholdId == householdId && item.UserId == userId &&
                    item.Status == MembershipStatus.Active, ct)
            ?? throw new KeyNotFoundException("Household not found.");
        var household = await FindHouseholdAsync(householdId, ct);
        if (household.IsArchived)
            throw new KeyNotFoundException("Household not found.");
        return member;
    }

    private async Task<HouseholdMember> RequireManagerAsync(Guid userId, Guid householdId, CancellationToken ct)
    {
        var member = await RequireMemberAsync(userId, householdId, ct);
        if (member.Role is not (HouseholdRole.Owner or HouseholdRole.Admin))
            throw new UnauthorizedAccessException("Household manager role required.");
        return member;
    }

    private async Task<Household> FindHouseholdAsync(Guid householdId, CancellationToken ct) =>
        await db.Households.SingleOrDefaultAsync(item => item.Id == householdId, ct)
        ?? throw new KeyNotFoundException("Household not found.");

    private async Task<Category> RequireExpenseCategoryAsync(Guid householdId, Guid categoryId, CancellationToken ct)
    {
        var category = await db.Categories.SingleOrDefaultAsync(
            item => item.HouseholdId == householdId && item.Id == categoryId, ct)
            ?? throw new KeyNotFoundException("Category not found.");
        if (!category.IsActive || category.Kind != CategoryKind.Expense)
            throw new ArgumentException("An active Expense category is required.");
        return category;
    }

    private async Task<RecurringExpense> FindRecurringExpenseAsync(
        Guid householdId, Guid recurringExpenseId, CancellationToken ct) =>
        await db.RecurringExpenses.SingleOrDefaultAsync(
            item => item.HouseholdId == householdId && item.Id == recurringExpenseId, ct)
        ?? throw new KeyNotFoundException("Recurring expense not found.");

    private static void EnsureCurrency(CurrencyCode householdCurrency, string requestCurrency)
    {
        if (householdCurrency != new CurrencyCode(requestCurrency))
            throw new ArgumentException("Transaction currency must match the household currency.");
    }

    private static RecurringExpenseFrequency ParseFrequency(string value) =>
        Enum.TryParse<RecurringExpenseFrequency>(value, true, out var frequency) && Enum.IsDefined(frequency)
            ? frequency
            : throw new ArgumentException("Invalid recurring expense frequency.");

    private static RecurringExpenseResponse Map(RecurringExpense item) =>
        new(item.Id, item.HouseholdId, item.CategoryId, item.Amount.Amount, item.Amount.Currency.Value,
            item.Frequency.ToString(), item.StartDate, item.NextOccurrenceOn, item.EndDate,
            item.Status.ToString(), item.Description, item.Merchant, item.CreatedAt);
}
