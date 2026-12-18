using FinOpsWatcher.Function.Abstractions;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace FinOpsWatcher.Function.Functions;

public sealed class DailyScanTimer(IScanOrchestrator orchestrator, ILogger<DailyScanTimer> logger)
{
    [Function(nameof(DailyScanTimer))]
    public async Task RunAsync(
        [TimerTrigger("%ScanSchedule%", RunOnStartup = false)] TimerInfo timer,
        CancellationToken cancellationToken)
    {
        if (timer.IsPastDue)
        {
            logger.LogWarning("Scheduled scan is past due; running now");
        }

        var result = await orchestrator.RunAsync(dryRun: false, cancellationToken);
        logger.LogInformation("Scheduled scan {RunId} finished with {FindingCount} findings", result.RunId, result.Findings.Count);
    }
}
