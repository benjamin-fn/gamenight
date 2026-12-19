/**
 * Turns a finishing order into placements. Each entry is { userId, tied }, where `tied` means "same place as
 * the player above": A, B (tied), C becomes 1, 1, 3.
 */
export function toPlacements(order) {
  let place = 1;
  return order.map(({ userId, tied }, index) => {
    if (index > 0 && !tied) place = index + 1;
    return { userId, placement: place, score: null };
  });
}

/** The result a pair of scores points to: 'a', 'b', 'draw', or null when a score is missing. */
export function resultFromScores(scoreA, scoreB) {
  if (scoreA === '' || scoreB === '') return null;
  const difference = Number(scoreA) - Number(scoreB);
  return difference === 0 ? 'draw' : difference > 0 ? 'a' : 'b';
}

export const parseScore = (score) => (score === '' ? null : Number(score));
