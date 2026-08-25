namespace PersonalSite.Application;

/// <summary>Result of applying a vote request to a post.</summary>
public readonly record struct VoteOutcome(
    int LikeDelta,
    int DislikeDelta,
    bool? YourVote)
{
    public static readonly VoteOutcome None = new(0, 0, null);
}

/// <summary>
/// Pure voting rules:
/// - no vote + request  -> new vote
/// - same vote again    -> vote removed (toggle off)
/// - opposite vote      -> switched
/// </summary>
public static class VoteDecision
{
    /// <param name="current">The visitor's existing vote: true=like, false=dislike, null=no vote.</param>
    /// <param name="requested">true=like, false=dislike.</param>
    public static VoteOutcome Apply(bool? current, bool requested) => (current, requested) switch
    {
        (null, true) => new VoteOutcome(+1, 0, true),
        (null, false) => new VoteOutcome(0, +1, false),
        (true, true) => new VoteOutcome(-1, 0, null),   // toggle like off
        (true, false) => new VoteOutcome(-1, +1, false), // like -> dislike
        (false, true) => new VoteOutcome(+1, -1, true),  // dislike -> like
        (false, false) => new VoteOutcome(0, -1, null)   // toggle dislike off
    };
}
