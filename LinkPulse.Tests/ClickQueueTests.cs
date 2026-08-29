using LinkPulse.Server.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LinkPulse.Tests;

public class ClickQueueTests
{
    [Fact]
    public void Signal_CoalescesRepeatedWakeUps()
    {
        var queue = new ClickQueue(NullLogger<ClickQueue>.Instance);

        Assert.True(queue.Signal());
        Assert.False(queue.Signal());
    }
}
