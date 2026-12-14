using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Presentation.Services;

public sealed class RecurringExpenseBackgroundService(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<RecurringExpenseBackgroundService> logger) : BackgroundService
{
    private static readonly TimeSpan DefaultInterval = TimeSpan.FromDays(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await RunOnceAsync(stoppingToken);
            using var timer = new PeriodicTimer(GetInterval());
            while (await timer.WaitForNextTickAsync(stoppingToken))
                await RunOnceAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var processor = scope.ServiceProvider.GetRequiredService<RecurringExpenseProcessor>();
            await processor.ProcessDueOccurrencesAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unexpected error while generating due recurring expenses.");
        }
    }

    private TimeSpan GetInterval()
    {
        var configuredValue = configuration["RecurringExpenses:ProcessingInterval"];
        if (TimeSpan.TryParse(configuredValue, out var interval) && interval >= TimeSpan.FromMinutes(1))
            return interval;

        if (!string.IsNullOrWhiteSpace(configuredValue))
            logger.LogWarning("Invalid recurring-expense processing interval {Interval}; using the daily default.", configuredValue);
        return DefaultInterval;
    }
}
