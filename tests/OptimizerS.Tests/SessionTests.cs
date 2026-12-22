using OptimizerS.Core;

public class SessionTests
{
    [Fact]
    public void NoReviewOrSelectionOnLaunch()
    {
        var state = new Session();
        Assert.Equal(0, state.SelectedCount);
        Assert.False(state.IsCurrent(Guid.Empty));
    }

    [Fact]
    public void RefreshInvalidatesOlderResults()
    {
        var state = new Session();
        var first = state.StartReview();
        Assert.True(state.IsCurrent(first));
        var next = state.StartReview();
        Assert.False(state.IsCurrent(first));
        Assert.True(state.IsCurrent(next));
        Assert.Equal(0, state.SelectedCount);
        state.Stop();
        Assert.False(state.IsCurrent(next));
    }
}
