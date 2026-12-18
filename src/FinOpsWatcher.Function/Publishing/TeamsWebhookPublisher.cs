using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Models;
using FinOpsWatcher.Function.Options;
using Microsoft.Extensions.Options;

namespace FinOpsWatcher.Function.Publishing;

/// <summary>Builds an Adaptive Card for Teams. Returns null when no finding meets the alert threshold.</summary>
public static class TeamsCardBuilder
{
    public const int MaxFacts = 10;

    public static JsonObject? Build(ScanResult result, decimal minMonthlyCostUsd, string? reportUrl)
    {
        var eligible = result.Findings
            .Where(f => f.Confidence != FindingConfidence.Low && f.EstimatedMonthlyCostUsd >= minMonthlyCostUsd)
            .OrderByDescending(f => f.EstimatedMonthlyCostUsd)
            .ToList();
        if (eligible.Count == 0)
        {
            return null;
        }

        var total = eligible.Sum(f => f.EstimatedMonthlyCostUsd);
        var facts = new JsonArray();
        foreach (var finding in eligible.Take(MaxFacts))
        {
            facts.Add(new JsonObject
            {
                ["title"] = $"{finding.Name} ({finding.Category})",
                ["value"] = $"${Money(finding.EstimatedMonthlyCostUsd)}/month · {finding.Confidence} confidence · {finding.Reason}"
            });
        }

        var body = new JsonArray
        {
            new JsonObject
            {
                ["type"] = "TextBlock",
                ["text"] = $"FinOps cost watcher: {eligible.Count} finding(s)",
                ["weight"] = "Bolder",
                ["size"] = "Medium",
                ["wrap"] = true
            },
            new JsonObject
            {
                ["type"] = "TextBlock",
                ["text"] = $"Estimated monthly savings (list-price estimate, not a billing figure): ${Money(total)}",
                ["wrap"] = true
            },
            new JsonObject { ["type"] = "FactSet", ["facts"] = facts }
        };

        var content = new JsonObject
        {
            ["$schema"] = "http://adaptivecards.io/schemas/adaptive-card.json",
            ["type"] = "AdaptiveCard",
            ["version"] = "1.4",
            ["body"] = body
        };

        if (reportUrl is not null)
        {
            content["actions"] = new JsonArray
            {
                new JsonObject
                {
                    ["type"] = "Action.OpenUrl",
                    ["title"] = "View full report",
                    ["url"] = reportUrl
                }
            };
        }

        return new JsonObject
        {
            ["type"] = "message",
            ["attachments"] = new JsonArray
            {
                new JsonObject
                {
                    ["contentType"] = "application/vnd.microsoft.card.adaptive",
                    ["content"] = content
                }
            }
        };
    }

    private static string Money(decimal value) => value.ToString("0.00", CultureInfo.InvariantCulture);
}

/// <summary>Posts the Teams alert card to an incoming webhook. Never logs or echoes the webhook URL.</summary>
public sealed class TeamsWebhookPublisher(
    HttpClient httpClient,
    IOptions<AlertOptions> alertOptions,
    IOptions<StorageOptions> storageOptions) : IFindingPublisher
{
    public async Task PublishAsync(ScanResult result, CancellationToken cancellationToken)
    {
        var webhook = alertOptions.Value.TeamsWebhookUrl;
        if (string.IsNullOrWhiteSpace(webhook))
        {
            return;
        }

        var reportUrl = BlobReportWriter.ReportUrl(storageOptions.Value, result);
        var card = TeamsCardBuilder.Build(result, alertOptions.Value.MinMonthlyCostUsdToAlert, reportUrl);
        if (card is null)
        {
            return;
        }

        try
        {
            using var response = await httpClient
                .PostAsync(webhook, JsonContent.Create(card), cancellationToken)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(
                    $"Teams webhook returned HTTP {(int)response.StatusCode} ({response.StatusCode}).");
            }
        }
        catch (HttpRequestException)
        {
            // The inner exception can contain the URL, so it is dropped on purpose.
            throw new InvalidOperationException("Teams webhook request failed (network error).");
        }
    }
}
