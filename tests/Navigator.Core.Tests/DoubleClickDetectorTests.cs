using Navigator.Core.Utilities;

namespace Navigator.Core.Tests;

public class DoubleClickDetectorTests
{
    private readonly DoubleClickDetector _clicks = new();

    private bool Press(int time, int x = 100, int y = 100) => _clicks.RegisterPress(time, x, y, maxInterval: 500, maxDistance: 6);

    [Fact]
    public void Two_quick_clicks_are_a_double_click()
    {
        Assert.False(Press(1000));
        Assert.True(Press(1500));
        Assert.True(_clicks.LastWasDouble);
        Assert.Equal(1500, _clicks.LastTime);
    }

    [Fact]
    public void Slow_or_distant_clicks_are_not()
    {
        Assert.False(Press(1000));
        Assert.False(Press(1501));
        Assert.False(Press(1600, x: 107));
        Assert.True(Press(1700, x: 113, y: 94));
    }

    [Fact]
    public void After_a_double_click_the_count_starts_again()
    {
        Assert.False(Press(1000));
        Assert.True(Press(1100));
        Assert.False(Press(1200));
        Assert.True(Press(1300));
    }

    [Fact]
    public void Another_button_interrupts_the_series()
    {
        Assert.False(Press(1000));
        _clicks.Reset();
        Assert.False(Press(1100));
    }

    [Fact]
    public void Works_when_the_windows_clock_wraps_around()
    {
        Assert.False(Press(int.MaxValue - 50));
        Assert.True(Press(int.MinValue + 50));
    }
}
