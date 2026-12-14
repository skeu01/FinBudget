using Domain.Common;
using Domain.Enums;
using Domain.ValueObjects;

namespace Domain.Entities;

public sealed class RecurringExpense : Entity, IHouseholdScoped
{
    private RecurringExpense()
    {
        Amount = null!;
    }

    public RecurringExpense(
        Guid householdId,
        Guid categoryId,
        Guid createdByMemberId,
        Money amount,
        RecurringExpenseFrequency frequency,
        DateOnly startDate,
        DateOnly? endDate = null,
        string? description = null,
        string? merchant = null)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(householdId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(categoryId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(createdByMemberId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(amount);
        ValidateAmount(amount);
        ValidateFrequency(frequency);
        ValidateDates(startDate, endDate);

        HouseholdId = householdId;
        CategoryId = categoryId;
        CreatedByMemberId = createdByMemberId;
        Amount = amount;
        Frequency = frequency;
        StartDate = startDate;
        AnchorDayOfMonth = startDate.Day;
        NextOccurrenceOn = startDate;
        EndDate = endDate;
        Description = NormalizeOptional(description);
        Merchant = NormalizeOptional(merchant);
        Status = RecurringExpenseStatus.Active;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public Guid HouseholdId { get; private set; }
    public Guid CategoryId { get; private set; }
    public Guid CreatedByMemberId { get; private set; }
    public Money Amount { get; private set; }
    public RecurringExpenseFrequency Frequency { get; private set; }
    public DateOnly StartDate { get; private set; }
    public int AnchorDayOfMonth { get; private set; }
    public DateOnly NextOccurrenceOn { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public RecurringExpenseStatus Status { get; private set; }
    public string? Description { get; private set; }
    public string? Merchant { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public void Revise(
        Guid categoryId,
        Money amount,
        RecurringExpenseFrequency frequency,
        DateOnly startDate,
        DateOnly? endDate,
        string? description,
        string? merchant)
    {
        EnsureNotFinished();
        ArgumentOutOfRangeException.ThrowIfEqual(categoryId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(amount);
        ValidateAmount(amount);
        ValidateFrequency(frequency);
        ValidateDates(startDate, endDate);

        var oldNextOccurrence = NextOccurrenceOn;
        CategoryId = categoryId;
        Amount = amount;
        Frequency = frequency;
        StartDate = startDate;
        AnchorDayOfMonth = startDate.Day;
        EndDate = endDate;
        Description = NormalizeOptional(description);
        Merchant = NormalizeOptional(merchant);
        NextOccurrenceOn = GetOccurrenceOnOrAfter(oldNextOccurrence);
    }

    public void Pause()
    {
        if (Status != RecurringExpenseStatus.Active)
            throw new InvalidOperationException("Only active recurring expenses can be paused.");
        Status = RecurringExpenseStatus.Paused;
    }

    public void Resume(DateOnly today)
    {
        if (Status != RecurringExpenseStatus.Paused)
            throw new InvalidOperationException("Only paused recurring expenses can be resumed.");

        var nextOccurrence = GetOccurrenceOnOrAfter(today);
        if (EndDate.HasValue && nextOccurrence > EndDate.Value)
        {
            Status = RecurringExpenseStatus.Finished;
            return;
        }

        NextOccurrenceOn = nextOccurrence;
        Status = RecurringExpenseStatus.Active;
    }

    public void Finish()
    {
        EnsureNotFinished();
        Status = RecurringExpenseStatus.Finished;
    }

    public void AdvanceOccurrence(DateOnly occurrenceOn)
    {
        if (Status != RecurringExpenseStatus.Active)
            throw new InvalidOperationException("Only active recurring expenses can advance.");
        if (occurrenceOn != NextOccurrenceOn)
            throw new InvalidOperationException("Only the next scheduled occurrence can be generated.");

        NextOccurrenceOn = GetOccurrenceAfter(occurrenceOn);
    }

    public DateOnly GetOccurrenceOnOrAfter(DateOnly minimumDate)
    {
        var monthsPerOccurrence = MonthsPerOccurrence(Frequency);
        var monthsFromStart = (minimumDate.Year - StartDate.Year) * 12 + minimumDate.Month - StartDate.Month;
        var occurrenceIndex = Math.Max(0, monthsFromStart / monthsPerOccurrence);
        var occurrence = GetOccurrenceAtIndex(occurrenceIndex, monthsPerOccurrence);
        if (occurrence < minimumDate)
            occurrence = GetOccurrenceAtIndex(occurrenceIndex + 1, monthsPerOccurrence);
        return occurrence;
    }

    private DateOnly GetOccurrenceAfter(DateOnly occurrenceOn)
    {
        var monthsPerOccurrence = MonthsPerOccurrence(Frequency);
        var monthsFromStart = (occurrenceOn.Year - StartDate.Year) * 12 + occurrenceOn.Month - StartDate.Month;
        var occurrenceIndex = Math.Max(0, monthsFromStart / monthsPerOccurrence) + 1;
        return GetOccurrenceAtIndex(occurrenceIndex, monthsPerOccurrence);
    }

    private DateOnly GetOccurrenceAtIndex(int index, int monthsPerOccurrence)
    {
        var month = StartDate.AddMonths(checked(index * monthsPerOccurrence));
        return new DateOnly(month.Year, month.Month, Math.Min(AnchorDayOfMonth, DateTime.DaysInMonth(month.Year, month.Month)));
    }

    private void EnsureNotFinished()
    {
        if (Status == RecurringExpenseStatus.Finished)
            throw new InvalidOperationException("Finished recurring expenses cannot be changed.");
    }

    private static int MonthsPerOccurrence(RecurringExpenseFrequency frequency) => frequency switch
    {
        RecurringExpenseFrequency.Monthly => 1,
        RecurringExpenseFrequency.Quarterly => 3,
        RecurringExpenseFrequency.Semiannual => 6,
        RecurringExpenseFrequency.Annual => 12,
        _ => throw new ArgumentOutOfRangeException(nameof(frequency))
    };

    private static void ValidateAmount(Money amount)
    {
        if (amount.Amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Expense amount must be greater than zero.");
    }

    private static void ValidateFrequency(RecurringExpenseFrequency frequency)
    {
        if (!Enum.IsDefined(frequency))
            throw new ArgumentOutOfRangeException(nameof(frequency));
    }

    private static void ValidateDates(DateOnly startDate, DateOnly? endDate)
    {
        if (endDate.HasValue && endDate.Value < startDate)
            throw new ArgumentException("The end date must not be before the start date.", nameof(endDate));
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
