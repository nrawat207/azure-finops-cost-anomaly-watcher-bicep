using Azure;
using Azure.Monitor.Query;
using Azure.Monitor.Query.Models;
using FinOpsWatcher.Function.Options;
using FinOpsWatcher.Function.Services;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace FinOpsWatcher.Tests.Services;

public sealed class AzureMonitorVmMetricsClientTests
{
    private static readonly DateTimeOffset Hour1 = new(2025, 1, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Hour2 = Hour1.AddHours(1);

    [Fact]
    public async Task MapsCpuAverageAndMaximumAndSumsNetworkPerHour()
    {
        var metricsClient = Substitute.For<MetricsQueryClient>();
        metricsClient.QueryResourceAsync(
                Arg.Any<string>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<MetricsQueryOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(Response.FromValue(
                BuildResult(
                    Metric("Percentage CPU",
                        Series(MonitorQueryModelFactory.MetricValue(Hour1, 10, null, 20, null, null),
                               MonitorQueryModelFactory.MetricValue(Hour2, 30, null, 40, null, null))),
                    Metric("Network In Total",
                        Series(MonitorQueryModelFactory.MetricValue(Hour1, null, null, null, 100, null),
                               MonitorQueryModelFactory.MetricValue(Hour2, null, null, null, 50, null))),
                    Metric("Network Out Total",
                        Series(MonitorQueryModelFactory.MetricValue(Hour1, null, null, null, 20, null)))),
                Substitute.For<Response>()));

        var client = new AzureMonitorVmMetricsClient(metricsClient);

        var series = await client.GetSeriesAsync(
            "/subscriptions/s/resourceGroups/rg/providers/Microsoft.Compute/virtualMachines/vm1",
            new IdleVmOptions { LookbackDays = 7 },
            TestContext.Current.CancellationToken);

        series.CpuAverage.Should().BeEquivalentTo([10d, 30d]);
        series.CpuMaximum.Should().BeEquivalentTo([20d, 40d]);
        series.NetworkBytesPerHour.Should().BeEquivalentTo([120d, 50d]);
    }

    [Fact]
    public async Task ReturnsEmptySeriesWhenMetricsAreMissing()
    {
        var metricsClient = Substitute.For<MetricsQueryClient>();
        metricsClient.QueryResourceAsync(
                Arg.Any<string>(),
                Arg.Any<IEnumerable<string>>(),
                Arg.Any<MetricsQueryOptions>(),
                Arg.Any<CancellationToken>())
            .Returns(Response.FromValue(BuildResult(), Substitute.For<Response>()));

        var client = new AzureMonitorVmMetricsClient(metricsClient);

        var series = await client.GetSeriesAsync("vm-id", new IdleVmOptions(), TestContext.Current.CancellationToken);

        series.CpuAverage.Should().BeEmpty();
        series.CpuMaximum.Should().BeEmpty();
        series.NetworkBytesPerHour.Should().BeEmpty();
    }

    private static MetricsQueryResult BuildResult(params MetricResult[] metrics) =>
        MonitorQueryModelFactory.MetricsQueryResult(null, "P7D", TimeSpan.FromHours(1), "Microsoft.Compute/virtualMachines", "westeurope", metrics);

    private static MetricResult Metric(string name, IEnumerable<MetricTimeSeriesElement> series) =>
        MonitorQueryModelFactory.MetricResult(name, "Microsoft.Insights/metrics", name, MetricUnit.Count, series);

    private static IEnumerable<MetricTimeSeriesElement> Series(params MetricValue[] values) =>
        [MonitorQueryModelFactory.MetricTimeSeriesElement(new Dictionary<string, string>(), values)];
}
