using Domain.Entities;
using Infrastructure.Persistence.Contexts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Backend.Tests.Finance;

public sealed class RecurringExpensePersistenceTests
{
    [Fact]
    public void ExpenseModelHasUniqueScheduleOccurrenceIndex()
    {
        var options = new DbContextOptionsBuilder<FinancialDbContext>()
            .UseNpgsql("Host=localhost;Database=financial;Username=postgres;Password=postgres")
            .Options;
        using var db = new FinancialDbContext(options);

        var expenseEntity = db.Model.FindEntityType(typeof(Expense))!;
        var occurrenceIndex = expenseEntity.GetIndexes()
            .Single(index => index.GetDatabaseName() == "ux_expenses_recurring_schedule_occurrence");

        Assert.True(occurrenceIndex.IsUnique);
        Assert.Equal(["RecurringExpenseId", "RecurringOccurrenceOn"],
            occurrenceIndex.Properties.Select(property => property.Name));
    }
}
