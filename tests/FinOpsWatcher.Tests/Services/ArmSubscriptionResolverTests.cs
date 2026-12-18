using Azure.Core;
using Azure.ResourceManager;
using FinOpsWatcher.Function.Options;
using FinOpsWatcher.Function.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FinOpsWatcher.Tests.Services;

public sealed class ArmSubscriptionResolverTests
{
    [Fact]
    public async Task ConfiguredSubscriptionsAreDeduplicatedWithoutCallingAzure()
    {
        var options = new ScanOptions { SubscriptionIds = ["sub-1", "SUB-1", "sub-2"] };
        var resolver = new ArmSubscriptionResolver(
            new ArmClient(new FakeCredential()),
            Microsoft.Extensions.Options.Options.Create(options),
            NullLogger<ArmSubscriptionResolver>.Instance);

        var ids = await resolver.ResolveAsync(TestContext.Current.CancellationToken);

        ids.Should().BeEquivalentTo(["sub-1", "sub-2"]);
    }

    private sealed class FakeCredential : TokenCredential
    {
        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            new("token", DateTimeOffset.UtcNow.AddHours(1));

        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken) =>
            ValueTask.FromResult(GetToken(requestContext, cancellationToken));
    }
}
