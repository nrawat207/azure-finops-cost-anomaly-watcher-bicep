using Azure.Core;
using Azure.Identity;
using Azure.ResourceManager;
using Azure.Monitor.Query;
using FinOpsWatcher.Function.Abstractions;
using FinOpsWatcher.Function.Detectors;
using FinOpsWatcher.Function.Options;
using FinOpsWatcher.Function.Pricing;
using FinOpsWatcher.Function.Publishing;
using FinOpsWatcher.Function.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

var builder = FunctionsApplication.CreateBuilder(args);

builder.Services.AddApplicationInsightsTelemetryWorkerService();
builder.Services.ConfigureFunctionsApplicationInsights();

// Managed identity in Azure; developer sign-in (az login / VS) locally. No secrets are stored.
builder.Services.AddSingleton<TokenCredential>(_ => new DefaultAzureCredential());
builder.Services.AddSingleton(sp => new ArmClient(sp.GetRequiredService<TokenCredential>()));
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddOptions<ScanOptions>()
    .Bind(builder.Configuration.GetSection(ScanOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddOptions<AlertOptions>()
    .Bind(builder.Configuration.GetSection(AlertOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddOptions<StorageOptions>()
    .Bind(builder.Configuration.GetSection(StorageOptions.SectionName))
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<ScanOptions>, ScanOptionsValidator>();
builder.Services.AddSingleton<IValidateOptions<AlertOptions>, AlertOptionsValidator>();
builder.Services.AddSingleton<IValidateOptions<StorageOptions>, StorageOptionsValidator>();

builder.Services.AddSingleton<ISubscriptionResolver, ArmSubscriptionResolver>();
builder.Services.AddSingleton<IArgClient, ArgClient>();
builder.Services.AddSingleton(sp => new MetricsQueryClient(sp.GetRequiredService<TokenCredential>()));
builder.Services.AddSingleton<IVmMetricsClient, AzureMonitorVmMetricsClient>();
builder.Services.AddSingleton<IWasteDetector, OrphanedDiskDetector>();
builder.Services.AddSingleton<IWasteDetector, OrphanedPublicIpDetector>();
builder.Services.AddSingleton<IWasteDetector, OrphanedNicDetector>();
builder.Services.AddSingleton<IWasteDetector, StoppedNotDeallocatedVmDetector>();
builder.Services.AddSingleton<IWasteDetector, IdleVmDetector>();
builder.Services.AddSingleton<IScanOrchestrator, ScanOrchestrator>();

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<ICostEstimator, RetailPriceCostEstimator>(client =>
{
    client.BaseAddress = new Uri(RetailPriceCostEstimator.BaseAddress);
    client.Timeout = TimeSpan.FromSeconds(30);
});
builder.Services.AddSingleton<IFindingPublisher, AppInsightsFindingPublisher>();
builder.Services.AddHttpClient<IFindingPublisher, TeamsWebhookPublisher>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(15);
});
builder.Services.AddSingleton<IReportWriter, BlobReportWriter>();

builder.Build().Run();
