using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

public sealed class RecurringExpenseConfiguration : IEntityTypeConfiguration<RecurringExpense>
{
    public void Configure(EntityTypeBuilder<RecurringExpense> builder)
    {
        builder.ConfigureEntity("recurring_expenses");
        builder.HasAlternateKey(expense => new { expense.HouseholdId, expense.Id });
        builder.HasIndex(expense => new { expense.HouseholdId, expense.Status, expense.NextOccurrenceOn });
        builder.Property(expense => expense.Frequency).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(expense => expense.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(expense => expense.StartDate).HasColumnType("date").IsRequired();
        builder.Property(expense => expense.NextOccurrenceOn).HasColumnType("date").IsRequired();
        builder.Property(expense => expense.EndDate).HasColumnType("date");
        builder.Property(expense => expense.AnchorDayOfMonth).IsRequired();
        builder.Property(expense => expense.Description).HasMaxLength(2000);
        builder.Property(expense => expense.Merchant).HasMaxLength(160);
        builder.Property(expense => expense.CreatedAt).IsRequired();
        builder.OwnsOne(expense => expense.Amount, money => money.ConfigureMoney("amount"));
        builder.Navigation(expense => expense.Amount).IsRequired();
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_recurring_expenses_amount_positive", "\"amount_amount\" > 0");
            table.HasCheckConstraint("ck_recurring_expenses_anchor_day", "\"AnchorDayOfMonth\" BETWEEN 1 AND 31");
            table.HasCheckConstraint("ck_recurring_expenses_dates", "\"EndDate\" IS NULL OR \"EndDate\" >= \"StartDate\"");
        });
        builder.ConfigureHouseholdScope(nameof(RecurringExpense.HouseholdId));
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(expense => new { expense.HouseholdId, expense.CategoryId })
            .HasPrincipalKey(category => new { category.HouseholdId, category.Id })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HouseholdMember>()
            .WithMany()
            .HasForeignKey(expense => new { expense.HouseholdId, expense.CreatedByMemberId })
            .HasPrincipalKey(member => new { member.HouseholdId, member.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
