namespace GameNight.Api.Domain;

/// <summary>
/// Builds a knockout bracket. All rounds are created up front, with empty places for players who are not
/// decided yet, so the whole tree can be shown from the start and advancing is a plain update.
/// </summary>
public static class BracketBuilder
{
    /// <param name="seededPlayers">Players from best to worst.</param>
    public static List<TournamentMatch> Build(IReadOnlyList<Guid> seededPlayers)
    {
        if (seededPlayers.Count < 2)
            throw new ArgumentException("A tournament needs at least two players.", nameof(seededPlayers));
        if (seededPlayers.Distinct().Count() != seededPlayers.Count)
            throw new ArgumentException("A player can only enter once.", nameof(seededPlayers));

        // A knockout only works out with 2, 4, 8, 16... places. The missing players become byes.
        var rounds = 1;
        while (1 << rounds < seededPlayers.Count)
            rounds++;

        var matches = new List<TournamentMatch>();
        for (var round = 1; round <= rounds; round++)
            for (var slot = 0; slot < 1 << (rounds - round); slot++)
                matches.Add(new TournamentMatch { Round = round, Slot = slot });

        var order = SeedOrder(1 << rounds);
        foreach (var match in matches.Where(m => m.Round == 1).ToList())
        {
            match.PlayerAId = PlayerAt(order[match.Slot * 2]);
            match.PlayerBId = PlayerAt(order[match.Slot * 2 + 1]);

            // The order always puts the better seed first, so only side B can be empty.
            if (match.PlayerBId is null)
            {
                match.WinnerId = match.PlayerAId;
                Advance(matches, match);
            }
        }

        return matches;

        Guid? PlayerAt(int seed) => seed <= seededPlayers.Count ? seededPlayers[seed - 1] : null;
    }

    /// <summary>
    /// Moves the winner to the next round. Two neighbouring slots feed one match, so the next slot is
    /// slot / 2, and an even slot fills side A while an odd one fills side B.
    /// </summary>
    /// <returns>False when the match was the final and there is no next round.</returns>
    public static bool Advance(IEnumerable<TournamentMatch> bracket, TournamentMatch finished)
    {
        var next = bracket.SingleOrDefault(m => m.Round == finished.Round + 1 && m.Slot == finished.Slot / 2);
        if (next is null)
            return false;

        if (finished.Slot % 2 == 0)
            next.PlayerAId = finished.WinnerId;
        else
            next.PlayerBId = finished.WinnerId;
        return true;
    }

    /// <summary>
    /// The standard seeding order, for example 1, 4, 2, 3 for four players. It keeps the best players
    /// apart as long as possible. Each doubling pairs every seed with the one that makes the sum
    /// size + 1, so the best always meets the worst.
    /// </summary>
    private static List<int> SeedOrder(int size)
    {
        List<int> order = [1];
        while (order.Count < size)
        {
            var sum = order.Count * 2 + 1;
            order = order.SelectMany(seed => new[] { seed, sum - seed }).ToList();
        }
        return order;
    }
}
