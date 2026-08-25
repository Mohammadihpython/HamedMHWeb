using PersonalSite.Application;
using Xunit;

namespace PersonalSite.Tests;

public class VoteDecisionTests
{
    [Fact]
    public void NoVote_Like_AddsLike()
    {
        var r = VoteDecision.Apply(null, requested: true);
        Assert.Equal(1, r.LikeDelta);
        Assert.Equal(0, r.DislikeDelta);
        Assert.True(r.YourVote);
    }

    [Fact]
    public void NoVote_Dislike_AddsDislike()
    {
        var r = VoteDecision.Apply(null, requested: false);
        Assert.Equal(0, r.LikeDelta);
        Assert.Equal(1, r.DislikeDelta);
        Assert.False(r.YourVote);
    }

    [Fact]
    public void SameLikeAgain_RemovesVote()
    {
        var r = VoteDecision.Apply(true, requested: true);
        Assert.Equal(-1, r.LikeDelta);
        Assert.Equal(0, r.DislikeDelta);
        Assert.Null(r.YourVote);
    }

    [Fact]
    public void SameDislikeAgain_RemovesVote()
    {
        var r = VoteDecision.Apply(false, requested: false);
        Assert.Equal(0, r.LikeDelta);
        Assert.Equal(-1, r.DislikeDelta);
        Assert.Null(r.YourVote);
    }

    [Fact]
    public void LikeThenDislike_Switches()
    {
        var r = VoteDecision.Apply(true, requested: false);
        Assert.Equal(-1, r.LikeDelta);
        Assert.Equal(+1, r.DislikeDelta);
        Assert.False(r.YourVote);
    }

    [Fact]
    public void DislikeThenLike_Switches()
    {
        var r = VoteDecision.Apply(false, requested: true);
        Assert.Equal(+1, r.LikeDelta);
        Assert.Equal(-1, r.DislikeDelta);
        Assert.True(r.YourVote);
    }

    [Fact]
    public void TotalsNeverGoNegative_WhenAppliedInSequence()
    {
        int likes = 0, dislikes = 0;
        bool? current = null;

        foreach (var request in new[] { true, true, false, false, true })
        {
            var r = VoteDecision.Apply(current, request);
            likes = Math.Max(0, likes + r.LikeDelta);
            dislikes = Math.Max(0, dislikes + r.DislikeDelta);
            current = r.YourVote;
        }

        Assert.True(likes >= 0 && dislikes >= 0);
        Assert.Equal((1, 0), (likes, dislikes)); // final state: liked
    }
}
