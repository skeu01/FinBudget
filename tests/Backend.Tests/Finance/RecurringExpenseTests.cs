using Domain.Entities;
using Domain.Enums;
using Domain.ValueObjects;
using FluentAssertions;
using Xunit;

namespace Backend.Tests.Finance;

public sealed class RecurringExpenseTests
{
    private static readonly CurrencyCode Eur = new("EUR");

    [Fact]
    public void MonthlySchedule_PreservesAnchorDayAcrossShortMonths()
    {
        var schedule = CreateSchedule(new DateOnly(2026, 1, 31));

        schedule.NextOccurrenceOn.Should().Be(new DateOnly(2026, 1, 31));
        schedule.AdvanceOccurrence(schedule.NextOccurrenceOn);
        schedule.NextOccurrenceOn.Should().Be(new DateOnly(2026, 2, 28));
        schedule.AdvanceOccurrence(schedule.NextOccurrenceOn);
        schedule.NextOccurrenceOn.Should().Be(new DateOnly(2026, 3, 31));
    }

    [Fact]
    public void Schedule_RevisingDoesNotMoveNextOccurrenceIntoThePast()
    {
        var schedule = CreateSchedule(new DateOnly(2026, 1, 31));
        schedule.AdvanceOccurrence(schedule.NextOccurrenceOn);

        schedule.Revise(Guid.NewGuid(), new Money(12, Eur), RecurringExpenseFrequency.Monthly,
            new DateOnly(2026, 1, 1), null, " revised ", null);

        schedule.NextOccurrenceOn.Should().Be(new DateOnly(2026, 3, 1));
        schedule.Description.Should().Be("revised");
    }

    [Fact]
    public void QuarterlySchedule_UsesOriginalDayAfterClipping()
    {
        var schedule = CreateSchedule(new DateOnly(2026, 8, 31), RecurringExpenseFrequency.Quarterly);

        schedule.AdvanceOccurrence(schedule.NextOccurrenceOn);
        schedule.NextOccurrenceOn.Should().Be(new DateOnly(2026, 11, 30));
        schedule.AdvanceOccurrence(schedule.NextOccurrenceOn);
        schedule.NextOccurrenceOn.Should().Be(new DateOnly(2027, 2, 28));
    }

    [Fact]
    public void SemiannualAndAnnualSchedulesAdvanceByTheirCalendarIntervals()
    {
        var semiannual = CreateSchedule(new DateOnly(2026, 8, 31), RecurringExpenseFrequency.Semiannual);
        semiannual.AdvanceOccurrence(semiannual.NextOccurrenceOn);
        semiannual.NextOccurrenceOn.Should().Be(new DateOnly(2027, 2, 28));
        semiannual.AdvanceOccurrence(semiannual.NextOccurrenceOn);
        semiannual.NextOccurrenceOn.Should().Be(new DateOnly(2027, 8, 31));

        var annual = CreateSchedule(new DateOnly(2024, 2, 29), RecurringExpenseFrequency.Annual);
        annual.AdvanceOccurrence(annual.NextOccurrenceOn);
        annual.NextOccurrenceOn.Should().Be(new DateOnly(2025, 2, 28));
        annual.AdvanceOccurrence(annual.NextOccurrenceOn);
        annual.NextOccurrenceOn.Should().Be(new DateOnly(2026, 2, 28));
        annual.AdvanceOccurrence(annual.NextOccurrenceOn);
        annual.NextOccurrenceOn.Should().Be(new DateOnly(2027, 2, 28));
        annual.AdvanceOccurrence(annual.NextOccurrenceOn);
        annual.NextOccurrenceOn.Should().Be(new DateOnly(2028, 2, 29));
    }

    [Fact]
    public void ScheduleSupportsPauseResumeAndFinishTransitions()
    {
        var schedule = CreateSchedule(new DateOnly(2026, 1, 1));

        schedule.Pause();
        schedule.Status.Should().Be(RecurringExpenseStatus.Paused);
        schedule.Resume(new DateOnly(2026, 1, 1));
        schedule.Finish();
        schedule.Status.Should().Be(RecurringExpenseStatus.Finished);
        var revise = () => schedule.Revise(Guid.NewGuid(), new Money(12, Eur),
            RecurringExpenseFrequency.Monthly, new DateOnly(2026, 1, 1), null, null, null);
        revise.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void ResumingAScheduleSkipsOccurrencesThatPassedWhileItWasPaused()
    {
        var schedule = CreateSchedule(new DateOnly(2026, 1, 31));
        schedule.Pause();

        schedule.Resume(new DateOnly(2026, 3, 15));

        schedule.Status.Should().Be(RecurringExpenseStatus.Active);
        schedule.NextOccurrenceOn.Should().Be(new DateOnly(2026, 3, 31));
    }

    [Fact]
    public void ExpenseCanCarryARecurringScheduleAndOccurrenceLink()
    {
        var schedule = CreateSchedule(new DateOnly(2026, 1, 31));
        var occurrence = new DateOnly(2026, 2, 28);
        var expense = new Expense(schedule.HouseholdId, schedule.CategoryId, schedule.CreatedByMemberId,
            schedule.Amount, occurrence, recurringExpenseId: schedule.Id, recurringOccurrenceOn: occurrence);

        schedule.Revise(Guid.NewGuid(), new Money(50, Eur), RecurringExpenseFrequency.Annual,
            new DateOnly(2026, 1, 31), null, "future only", "new merchant");

        expense.Amount.Amount.Should().Be(12);
        expense.RecurringExpenseId.Should().Be(schedule.Id);
        expense.RecurringOccurrenceOn.Should().Be(occurrence);
    }

    private static RecurringExpense CreateSchedule(
        DateOnly startDate, RecurringExpenseFrequency frequency = RecurringExpenseFrequency.Monthly) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new Money(12, Eur), frequency, startDate);
}
