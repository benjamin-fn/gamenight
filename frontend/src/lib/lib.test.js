import { describe, expect, it } from 'vitest';
import { isPlayable, roundName, toRounds } from './bracket.js';
import { resultFromScores, toPlacements } from './placements.js';
import { placeOnTrack, ratingTicks, toChartRows } from './ratings.js';

describe('placements', () => {
  it('shares a place between tied players and skips the next one', () => {
    const order = [{ userId: 'a' }, { userId: 'b', tied: true }, { userId: 'c' }, { userId: 'd', tied: true }];
    expect(toPlacements(order).map((p) => p.placement)).toEqual([1, 1, 3, 3]);
  });

  it('ignores a tie on the first player, who has nobody to tie with', () => {
    expect(toPlacements([{ userId: 'a', tied: true }, { userId: 'b' }]).map((p) => p.placement)).toEqual([1, 2]);
  });

  it('reads the result from the scores as numbers, not as text', () => {
    expect(resultFromScores('10', '9')).toBe('a');
    expect(resultFromScores('0', '1')).toBe('b');
    expect(resultFromScores('2', '2')).toBe('draw');
    expect(resultFromScores('2', '')).toBe(null);
  });
});

describe('bracket', () => {
  it('groups matches by round and sorts them by slot', () => {
    const rounds = toRounds([
      { round: 2, slot: 0 },
      { round: 1, slot: 1 },
      { round: 1, slot: 0 },
    ]);
    expect(rounds.map((r) => r.map((m) => m.slot))).toEqual([[0, 1], [0]]);
  });

  it('names rounds from the end', () => {
    expect([0, 1, 2, 3].map((i) => roundName(i, 4))).toEqual(['Round 1', 'Quarterfinals', 'Semifinals', 'Final']);
  });

  it('only lets decided pairs without a winner be played', () => {
    expect(isPlayable({ playerA: {}, playerB: {}, winnerId: null })).toBe(true);
    expect(isPlayable({ playerA: {}, playerB: null, winnerId: null })).toBe(false);
    expect(isPlayable({ playerA: {}, playerB: {}, winnerId: 'a' })).toBe(false);
  });
});

describe('ratings', () => {
  it('carries the latest rating in each game forward', () => {
    const rows = toChartRows([
      { gameId: 'fifa', rating: 1016, playedAt: '2025-01-01T10:00:00Z' },
      { gameId: 'darts', rating: 984, playedAt: '2025-01-02T10:00:00Z' },
      { gameId: 'fifa', rating: 1031, playedAt: '2025-01-03T10:00:00Z' },
    ]);
    expect(rows.map(({ fifa, darts }) => [fifa, darts])).toEqual([[1016, undefined], [1016, 984], [1031, 984]]);
  });

  it('puts pawns with close ratings in separate lanes', () => {
    const { pawns, lanes, squares } = placeOnTrack([{ rating: 1000 }, { rating: 1002 }, { rating: 1200 }]);
    expect(lanes).toBe(2);
    expect(pawns.map((p) => p.lane)).toEqual([0, 1, 0]);
    expect(squares[0]).toBeLessThan(1000);
    expect(pawns.every((p) => p.position > 0 && p.position < 100)).toBe(true);
  });

  it('covers all ratings and the start rating with round ticks', () => {
    expect(ratingTicks([912, 1063])).toEqual([900, 950, 1000, 1050, 1100]);
    expect(ratingTicks([1120])).toEqual([1000, 1050, 1100, 1150]);
  });

  it('handles an empty leaderboard', () => {
    expect(placeOnTrack([]).pawns).toEqual([]);
  });
});
