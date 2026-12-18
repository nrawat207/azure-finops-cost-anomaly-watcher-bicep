using System.Net;
using System.Web;
using FinOpsWatcher.Function.Abstractions;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace FinOpsWatcher.Function.Functions;

public sealed class ManualScanHttp(IScanOrchestrator orchestrator, ILogger<ManualScanHttp> logger)
{
    /// <summary>GET /api/scan?dryRun=true|false. Dry-run skips alerts and report writes; defaults to false.</summary>
    [Function(nameof(ManualScanHttp))]
    public async Task<HttpResponseData> RunAsync(
        [HttpTrigger(AuthorizationLevel.Function, "get", Route = "scan")] HttpRequestData request,
        CancellationToken cancellationToken)
    {
        var dryRunRaw = HttpUtility.ParseQueryString(request.Url.Query)["dryRun"];
        var dryRun = false;
        if (!string.IsNullOrEmpty(dryRunRaw) && !bool.TryParse(dryRunRaw, out dryRun))
        {
            var badRequest = request.CreateResponse(HttpStatusCode.BadRequest);
            await badRequest.WriteAsJsonAsync(new { error = "dryRun must be 'true' or 'false'." }, cancellationToken);
            return badRequest;
        }

        logger.LogInformation("Manual scan requested, dryRun={DryRun}", dryRun);
        var result = await orchestrator.RunAsync(dryRun, cancellationToken);

        var response = request.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(result, cancellationToken);
        return response;
    }
}
