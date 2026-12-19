import { parseScore, resultFromScores } from '../lib/placements.js';

export const emptyDuel = { playerA: '', playerB: '', scoreA: '', scoreB: '', result: null };

/** The participants for the API, or null while something is missing. */
export function toDuelParticipants({ playerA, playerB, scoreA, scoreB, result }) {
  if (!playerA || !playerB || playerA === playerB || !result) return null;
  return [
    { userId: playerA, placement: result === 'b' ? 2 : 1, score: parseScore(scoreA) },
    { userId: playerB, placement: result === 'a' ? 2 : 1, score: parseScore(scoreB) },
  ];
}

/**
 * Two players, their scores and the result. Entering scores picks the result, but it can still be changed,
 * because a tied game may have been settled on penalties. Used both for single matches and tournaments,
 * where the players are fixed.
 */
export default function DuelFields({ value, onChange, members, allowDraw, fixedPlayers = false }) {
  const nameOf = (id, fallback) => members.find((m) => m.id === id)?.displayName ?? fallback;

  function setScore(key, score) {
    const next = { ...value, [key]: score };
    const suggested = resultFromScores(next.scoreA, next.scoreB);
    if (suggested) next.result = suggested === 'draw' && !allowDraw ? null : suggested;
    onChange(next);
  }

  const side = (letter, label) => {
    const playerKey = `player${letter}`;
    const scoreKey = `score${letter}`;
    const other = value[letter === 'A' ? 'playerB' : 'playerA'];
    return (
      <div className="duel-side">
        {fixedPlayers ? (
          <strong className="duel-name">{nameOf(value[playerKey])}</strong>
        ) : (
          <label>
            {label}
            <select value={value[playerKey]} onChange={(e) => onChange({ ...value, [playerKey]: e.target.value })}>
              <option value="">Choose player</option>
              {members.filter((m) => m.id !== other).map((m) => (
                <option key={m.id} value={m.id}>{m.displayName}</option>
              ))}
            </select>
          </label>
        )}
        <label>
          Score (optional)
          <input
            type="number"
            inputMode="numeric"
            min="0"
            max="1000000"
            step="1"
            value={value[scoreKey]}
            onChange={(e) => setScore(scoreKey, e.target.value)}
          />
        </label>
      </div>
    );
  };

  const results = [
    ['a', `${nameOf(value.playerA, 'Player 1')} won`],
    ...(allowDraw ? [['draw', 'Draw']] : []),
    ['b', `${nameOf(value.playerB, 'Player 2')} won`],
  ];

  return (
    <>
      <div className="duel">
        {side('A', 'Player 1')}
        {side('B', 'Player 2')}
      </div>
      <fieldset>
        <legend>Result</legend>
        <div className="chips">
          {results.map(([key, label]) => (
            <label key={key} className="chip">
              <input
                type="radio"
                name="result"
                checked={value.result === key}
                onChange={() => onChange({ ...value, result: key })}
              />
              {label}
            </label>
          ))}
        </div>
      </fieldset>
    </>
  );
}
