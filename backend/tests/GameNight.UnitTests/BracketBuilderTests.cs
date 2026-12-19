using GameNight.Api.Domain;

namespace GameNight.UnitTests;

public class BracketBuilderTests
{
    private static Guid[] Players(int count) => Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToArray();

    [Theory]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(4, 2)]
    [InlineData(5, 3)]
    [InlineData(8, 3)]
    [InlineData(9, 4)]
    public void Number_of_rounds_follows_the_next_power_of_two(int players, int rounds)
    {
        var bracket = BracketBuilder.Build(Players(players));

        Assert.Equal(rounds, bracket.Max(m => m.Round));
        Assert.Equal((1 << rounds) - 1, bracket.Count);
        Assert.Single(bracket, m => m.Round == rounds);
    }

    [Fact]
    public void Four_players_meet_as_1v4_and_2v3()
    {
        var p = Players(4);

        var firstRound = BracketBuilder.Build(p).Where(m => m.Round == 1).OrderBy(m => m.Slot).ToList();

        Assert.Equal((p[0], p[3]), (firstRound[0].PlayerAId, firstRound[0].PlayerBId));
        Assert.Equal((p[1], p[2]), (firstRound[1].PlayerAId, firstRound[1].PlayerBId));
    }

    [Fact]
    public void The_two_best_seeds_are_on_different_halves()
    {
        var p = Players(8);

        var firstRound = BracketBuilder.Build(p).Where(m => m.Round == 1).ToList();
        int SlotOf(Guid player) => firstRound.Single(m => m.PlayerAId == player || m.PlayerBId == player).Slot;

        Assert.True(SlotOf(p[0]) < 2);
        Assert.True(SlotOf(p[1]) >= 2);
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(11)]
    public void Byes_go_to_the_best_seeds_who_start_in_round_two(int count)
    {
        var p = Players(count);
        var bracket = BracketBuilder.Build(p);
        var size = 1 << bracket.Max(m => m.Round);

        var byes = bracket.Where(m => m.Round == 1 && m.PlayerBId is null).ToList();

        Assert.Equal(p.Take(size - count).ToHashSet(), byes.Select(m => m.WinnerId!.Value).ToHashSet());
        foreach (var bye in byes)
        {
            var next = bracket.Single(m => m.Round == 2 && m.Slot == bye.Slot / 2);
            Assert.Equal(bye.WinnerId, bye.Slot % 2 == 0 ? next.PlayerAId : next.PlayerBId);
        }
    }

    [Theory]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(16)]
    public void Everyone_plays_exactly_once_in_the_first_round(int count)
    {
        var p = Players(count);

        var seated = BracketBuilder.Build(p).Where(m => m.Round == 1)
            .SelectMany(m => new[] { m.PlayerAId, m.PlayerBId }).OfType<Guid>().ToList();

        Assert.Equal(count, seated.Count);
        Assert.Equal(p.ToHashSet(), seated.ToHashSet());
    }

    [Fact]
    public void Playing_every_match_leaves_one_champion()
    {
        var p = Players(6);
        var bracket = BracketBuilder.Build(p);

        foreach (var match in bracket.Where(m => m.WinnerId is null).OrderBy(m => m.Round).ToList())
        {
            Assert.NotNull(match.PlayerAId);
            Assert.NotNull(match.PlayerBId);
            match.WinnerId = match.PlayerBId;
            BracketBuilder.Advance(bracket, match);
        }

        Assert.NotNull(bracket.MaxBy(m => m.Round)!.WinnerId);
    }

    [Fact]
    public void The_same_player_cannot_enter_twice()
    {
        var player = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => BracketBuilder.Build([player, player]));
    }
}
