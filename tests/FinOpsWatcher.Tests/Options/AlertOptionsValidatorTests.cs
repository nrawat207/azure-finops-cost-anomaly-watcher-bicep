using FinOpsWatcher.Function.Options;
using FluentAssertions;
using Xunit;

namespace FinOpsWatcher.Tests.Options;

public sealed class AlertOptionsValidatorTests
{
    [Fact]
    public void ValidateAllowsMissingWebhook()
    {
        var result = new AlertOptionsValidator().Validate(null, new AlertOptions { TeamsWebhookUrl = null });

        result.Failed.Should().BeFalse();
    }

    [Fact]
    public void ValidateRejectsNonHttpsWebhook()
    {
        var result = new AlertOptionsValidator().Validate(null, new AlertOptions { TeamsWebhookUrl = "http://example.test/hook" });

        result.Failed.Should().BeTrue();
    }
}
