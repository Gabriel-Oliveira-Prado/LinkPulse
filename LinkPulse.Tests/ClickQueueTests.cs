using LinkPulse.Server.Models;
using LinkPulse.Server.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LinkPulse.Tests;

public class ClickQueueTests
{
    [Fact]
    public void TryEnqueue_WhenCapacityIsReached_DropsNewClick()
    {
        var queue = new ClickQueue(NullLogger<ClickQueue>.Instance);

        for (int index = 0; index < 10_000; index++)
            Assert.True(queue.TryEnqueue(CreateClick()));

        Assert.False(queue.TryEnqueue(CreateClick()));
    }

    private static Click CreateClick() => new()
    {
        Id = Guid.NewGuid(),
        LinkId = Guid.NewGuid(),
        Timestamp = DateTimeOffset.UtcNow,
        DeviceType = "Desktop"
    };
}
