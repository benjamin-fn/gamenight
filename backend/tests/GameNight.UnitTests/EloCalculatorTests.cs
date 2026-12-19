using GameNight.Api.Domain;

namespace GameNight.UnitTests;

public class EloCalculatorTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly Guid C = Guid.NewGuid();
    private static readonly Guid D = Guid.NewGuid();

    [Fact]
    public void Equal_players_move_half_of_K()
    {
        var result = EloCalculator.Calculate([new(A, 1000, 1), new(B, 1000, 2)]);

        Assert.Equal(1016, result[A], 6);
        Assert.Equal(984, result[B], 6);
    }

    [Fact]
    public void An_upset_moves_more_points_than_an_expected_win()
    {
        var expectedWin = EloCalculator.Calculate([new(A, 1400, 1), new(B, 1000, 2)]);
        var upset = EloCalculator.Calculate([new(A, 1400, 2), new(B, 1000, 1)]);

        // A 400 point gap means the favourite is expected to score 10/11.
        Assert.Equal(32.0 / 11, expectedWin[A] - 1400, 6);
        Assert.Equal(32.0 * 10 / 11, upset[B] - 1000, 6);
    }

    [Fact]
    public void A_draw_changes_nothing_between_equals_but_helps_the_underdog()
    {
        var equals = EloCalculator.Calculate([new(A, 1000, 1), new(B, 1000, 1)]);
        var unequal = EloCalculator.Calculate([new(A, 1200, 1), new(B, 1000, 1)]);

        Assert.Equal(1000, equals[A], 6);
        Assert.True(unequal[A] < 1200);
        Assert.True(unequal[B] > 1000);
    }

    [Fact]
    public void Multiplayer_spreads_the_points_by_placement()
    {
        var result = EloCalculator.Calculate([new(A, 1000, 1), new(B, 1000, 2), new(C, 1000, 3), new(D, 1000, 4)]);

        // First place beats three equals, at K/3 each: 3 * (32/3) * 0.5 = 16, the same as a 1v1 win.
        Assert.Equal(1016, result[A], 6);
        Assert.Equal(1000 + 16.0 / 3, result[B], 6);
        Assert.Equal(1000 - 16.0 / 3, result[C], 6);
        Assert.Equal(984, result[D], 6);
    }

    [Fact]
    public void Points_are_only_moved_between_players_never_created()
    {
        var result = EloCalculator.Calculate([new(A, 1310, 3), new(B, 1105, 1), new(C, 870, 1), new(D, 1000, 4)]);

        Assert.Equal(1310 + 1105 + 870 + 1000, result.Values.Sum(), 6);
    }

    [Fact]
    public void The_order_of_the_players_does_not_matter()
    {
        var one = EloCalculator.Calculate([new(A, 1310, 3), new(B, 1105, 1), new(C, 870, 2)]);
        var other = EloCalculator.Calculate([new(C, 870, 2), new(A, 1310, 3), new(B, 1105, 1)]);

        foreach (var player in new[] { A, B, C })
            Assert.Equal(one[player], other[player], 6);
    }

    [Fact]
    public void One_player_is_not_a_match() =>
        Assert.Throws<ArgumentException>(() => EloCalculator.Calculate([new(A, 1000, 1)]));
}
