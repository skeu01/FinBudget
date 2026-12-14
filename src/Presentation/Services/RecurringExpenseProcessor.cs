using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Presentation.Services;

public sealed class RecurringExpenseProcessor(FinancialDbContext db)
{
    private const string OccurrenceConstraint = "ux_expenses_recurring_schedule_occurrence";

    public async Task ProcessDueOccurrencesAsync(CancellationToken cancellationToken)
    {
        var scheduleIds = await db.RecurringExpenses.AsNoTracking()
            .Where(item => item.Status == RecurringExpenseStatus.Active)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);

        foreach (var scheduleId in scheduleIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await ProcessScheduleAsync(scheduleId, cancellationToken);
        }
    }

    private async Task ProcessScheduleAsync(Guid scheduleId, CancellationToken cancellationToken)
    {
        while (true)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var schedule = await db.RecurringExpenses.SingleOrDefaultAsync(
                item => item.Id == scheduleId, cancellationToken);
            if (schedule is null || schedule.Status != RecurringExpenseStatus.Active)
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            var household = await db.Households.SingleAsync(
                item => item.Id == schedule.HouseholdId, cancellationToken);
            if (household.IsArchived)
            {
                schedule.Finish();
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(household.TimeZone);
            var localToday = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, timeZone).Date);
            if (schedule.EndDate.HasValue && schedule.NextOccurrenceOn > schedule.EndDate.Value)
            {
                schedule.Finish();
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            if (schedule.NextOccurrenceOn > localToday)
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }

            var occurrenceOn = schedule.NextOccurrenceOn;
            var expense = new Expense(
                schedule.HouseholdId,
                schedule.CategoryId,
                schedule.CreatedByMemberId,
                schedule.Amount,
                occurrenceOn,
                schedule.Description,
                schedule.Merchant,
                recurringExpenseId: schedule.Id,
                recurringOccurrenceOn: occurrenceOn);
            schedule.AdvanceOccurrence(occurrenceOn);
            await db.Expenses.AddAsync(expense, cancellationToken);

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsOccurrenceConflict(exception))
            {
                await transaction.RollbackAsync(cancellationToken);
                db.ChangeTracker.Clear();
            }
        }
    }

    private static bool IsOccurrenceConflict(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: OccurrenceConstraint
        };
}
