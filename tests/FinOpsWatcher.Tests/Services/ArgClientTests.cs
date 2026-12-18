using Azure.Core;
using Azure.ResourceManager;
using FinOpsWatcher.Function.Services;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace FinOpsWatcher.Tests.Services;

public sealed class ArgClientTests
{
    [Fact]
    public async Task QueryAsyncRejectsBlankKqlBeforeCallingAzure()
    {
        var client = new ArgClient(new ArmClient(Substitute.For<TokenCredential>()));

        var act = () => client.QueryAsync("  ", [], TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task QueryAsyncRejectsNullSubscriptionListBeforeCallingAzure()
    {
        var client = new ArgClient(new ArmClient(Substitute.For<TokenCredential>()));

        var act = () => client.QueryAsync("Resources | project id", null!, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }
}
