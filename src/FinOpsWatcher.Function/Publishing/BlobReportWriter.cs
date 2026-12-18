using System.Globalization;
using System.Text;
using System.Text.Json;
using Azure.Core;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FinOpsWatcher.Function.Publishing;

/// <summary>Writes one JSON and one CSV report per run to blob storage, using the Function's managed identity.</summary>
public sealed class BlobReportWriter(
    TokenCredential credential,
    IOptions<StorageOptions> storageOptions,
    ILogger<BlobReportWriter> logger) : IReportWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task WriteAsync(ScanResult result, CancellationToken cancellationToken)
    {
        var storage = storageOptions.Value;
        if (string.IsNullOrWhiteSpace(storage.AccountName))
        {
            return;
        }

        var container = new BlobContainerClient(
            new Uri($"{EndpointFor(storage.AccountName)}/{Uri.EscapeDataString(storage.ReportsContainer)}"), credential);
        await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);

        var document = new ScanReportDocument(
            result.RunId,
            result.StartedUtc,
            result.Duration.TotalSeconds,
            result.SubscriptionsScanned,
            result.TotalEstimatedMonthlySavingsUsd,
            result.Findings,
            result.Errors);

        var json = JsonSerializer.SerializeToUtf8Bytes(document, JsonOptions);
        var csv = Encoding.UTF8.GetBytes(FindingCsvFormatter.Format(result));

        await UploadAsync(container, ReportPath(result, "json"), json, "application/json", cancellationToken).ConfigureAwait(false);
        await UploadAsync(container, ReportPath(result, "csv"), csv, "text/csv", cancellationToken).ConfigureAwait(false);

        logger.LogInformation("Wrote scan report {RunId} to container {Container}.", result.RunId, storage.ReportsContainer);
    }

    /// <summary>Deterministic blob path, so the Teams card can link to the report before it is written.</summary>
    public static string ReportPath(ScanResult result, string extension) =>
        $"{result.StartedUtc.UtcDateTime.ToString("yyyy'/'MM'/'dd", CultureInfo.InvariantCulture)}/scan-{Uri.EscapeDataString(result.RunId)}.{extension}";

    /// <summary>Full blob URL of the JSON report, or null when report storage is disabled.</summary>
    public static string? ReportUrl(StorageOptions storage, ScanResult result)
    {
        if (string.IsNullOrWhiteSpace(storage.AccountName))
        {
            return null;
        }

        return $"{EndpointFor(storage.AccountName)}/{Uri.EscapeDataString(storage.ReportsContainer)}/{ReportPath(result, "json")}";
    }

    private static string EndpointFor(string accountName) => $"https://{accountName}.blob.core.windows.net";

    private static async Task UploadAsync(
        BlobContainerClient container,
        string path,
        byte[] content,
        string contentType,
        CancellationToken cancellationToken)
    {
        var blob = container.GetBlobClient(path);
        var options = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        };
        await blob.UploadAsync(new BinaryData(content), options, cancellationToken).ConfigureAwait(false);
    }

    private sealed record ScanReportDocument(
        string RunId,
        DateTimeOffset StartedUtc,
        double DurationSeconds,
        int SubscriptionsScanned,
        decimal TotalEstimatedMonthlySavingsUsd,
        IReadOnlyList<WasteFinding> Findings,
        IReadOnlyList<ScanError> Errors);
}
