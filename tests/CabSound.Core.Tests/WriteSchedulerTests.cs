using CabSound.Core;
using Xunit;

namespace CabSound.Core.Tests;

public class WriteSchedulerTests
{
    [Fact]
    public void Include_DueAfterDelayFromLastChange()
    {
        var s = new WriteScheduler();
        s.IncludeChanged(0);
        s.IncludeChanged(200);

        Assert.False(s.Due(400).Include);
        Assert.True(s.Due(500).Include);
        Assert.False(s.Due(600).Include);
    }

    [Fact]
    public void Data_DueAfterTwoSeconds()
    {
        var s = new WriteScheduler();
        s.DataChanged(0);

        Assert.False(s.Due(1999).Data);
        Assert.True(s.Due(2000).Data);
    }

    [Fact]
    public void TakeAll_ReturnsPendingAndClears()
    {
        var s = new WriteScheduler();
        s.IncludeChanged(0);
        s.DataChanged(0);

        Assert.Equal((true, true), s.TakeAll());
        Assert.Equal((false, false), s.TakeAll());
    }

    [Fact]
    public void NothingChanged_NothingDue()
    {
        Assert.Equal((false, false), new WriteScheduler().Due(10_000));
    }
}
