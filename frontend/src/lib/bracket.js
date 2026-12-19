/** Groups the flat list of bracket matches into rounds, first round first. */
export function toRounds(matches) {
  const rounds = [];
  for (const match of matches) (rounds[match.round - 1] ??= []).push(match);
  return rounds.map((round) => round.toSorted((a, b) => a.slot - b.slot));
}

export function roundName(index, roundCount) {
  const fromEnd = roundCount - 1 - index;
  return ['Final', 'Semifinals', 'Quarterfinals'][fromEnd] ?? `Round ${index + 1}`;
}

export const isPlayable = (match) => !match.winnerId && Boolean(match.playerA && match.playerB);
