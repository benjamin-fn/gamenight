/**
 * Turns the rating history into rows for the chart: one row per match, with the rating in every game the
 * player has started. Repeating the latest rating lets the tooltip show all games at any point in time.
 */
export function toChartRows(history) {
  const current = {};
  return history.map((point) => {
    current[point.gameId] = point.rating;
    return { time: new Date(point.playedAt).getTime(), ...current };
  });
}

/** Round numbers for the rating axis. The start rating is always included, since the chart marks it. */
export function ratingTicks(ratings, step = 50) {
  const first = Math.floor(Math.min(1000, ...ratings) / step) * step;
  const last = Math.ceil(Math.max(1000 + step, ...ratings) / step) * step;
  return Array.from({ length: (last - first) / step + 1 }, (_, i) => first + i * step);
}

/**
 * Places the pawns on the score track. Players with nearly the same rating would cover each other, so each
 * pawn takes the lowest lane where it has room.
 *
 * @param {{ rating: number }[]} players
 * @param {number} minGap the smallest distance between two pawns in a lane, in percent of the track
 */
export function placeOnTrack(players, { step = 50, minGap = 7 } = {}) {
  if (players.length === 0) return { squares: [], pawns: [], lanes: 0 };

  // Half a step of air on both sides, so nobody stands on the edge of the board.
  const ratings = players.map((p) => p.rating);
  const min = Math.floor((Math.min(...ratings) - step / 2) / step) * step;
  const max = Math.ceil((Math.max(...ratings) + step / 2) / step) * step;

  const lastInLane = [];
  const pawns = players
    .toSorted((a, b) => a.rating - b.rating)
    .map((player) => {
      const position = ((player.rating - min) / (max - min)) * 100;
      let lane = lastInLane.findIndex((last) => position - last >= minGap);
      if (lane === -1) lane = lastInLane.length;
      lastInLane[lane] = position;
      return { ...player, position, lane };
    });

  const squares = Array.from({ length: (max - min) / step }, (_, i) => min + i * step);
  return { squares, pawns, lanes: lastInLane.length };
}
