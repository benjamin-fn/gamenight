namespace GameNight.Api.Domain;

/// <param name="Placement">1 is best. Equal placements count as a draw between those players.</param>
public readonly record struct EloEntry(Guid UserId, double Rating, int Placement);

/// <summary>
/// Elo rating: points move from the loser to the winner, and the more surprising the result, the more
/// points move. Pure functions without a database, so the rules can be tested on their own.
/// </summary>
public static class EloCalculator
{
    public const double StartRating = 1000;

    /// <summary>
    /// The most points one match can move. 32 is a common choice for casual play: ratings settle within
    /// a few evenings, but one lucky night does not turn the leaderboard upside down.
    /// </summary>
    public const double K = 32;

    /// <summary>Returns the new rating for every player in the match.</summary>
    /// <remarks>
    /// Elo is defined for two players. A match with n players is treated as everyone playing everyone,
    /// with the better placement winning each pair. K is divided by the n - 1 opponents, because a
    /// six-player poker night would otherwise swing ratings five times as much as a FIFA match. With two
    /// players this is exactly the classic formula, so 1v1 games need no special case.
    /// </remarks>
    public static IReadOnlyDictionary<Guid, double> Calculate(IReadOnlyCollection<EloEntry> players)
    {
        if (players.Count < 2)
            throw new ArgumentException("A match needs at least two players.", nameof(players));

        var k = K / (players.Count - 1);

        // Every change is based on the ratings before the match. Updating them along the way would make
        // the result depend on the order of the players.
        return players.ToDictionary(
            player => player.UserId,
            player => player.Rating + players
                .Where(opponent => opponent.UserId != player.UserId)
                .Sum(opponent => k * (ActualScore(player, opponent) - ExpectedScore(player.Rating, opponent.Rating))));
    }

    /// <summary>
    /// The expected result between 0 and 1. Equal ratings give 0.5. The constant 400 sets the scale: a
    /// player 400 points ahead is expected to win ten times as often.
    /// </summary>
    public static double ExpectedScore(double rating, double opponentRating) =>
        1 / (1 + Math.Pow(10, (opponentRating - rating) / 400));

    private static double ActualScore(EloEntry player, EloEntry opponent) =>
        player.Placement.CompareTo(opponent.Placement) switch
        {
            < 0 => 1,
            0 => 0.5,
            > 0 => 0,
        };
}
