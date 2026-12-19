import { isPlayable, roundName, toRounds } from '../lib/bracket.js';

/** The knockout tree. Each round is a column, and every match sits halfway between the two that feed it. */
export default function Bracket({ tournament, onPlay }) {
  const rounds = toRounds(tournament.matches);

  return (
    <div className="bracket">
      {rounds.map((matches, index) => (
        <section key={index} className="round" aria-label={roundName(index, rounds.length)}>
          <h3>{roundName(index, rounds.length)}</h3>
          <div className="round-matches">
            {matches.map((match) => (
              <div key={match.id} className="slot">
                <BracketMatch match={match} onPlay={onPlay} />
              </div>
            ))}
          </div>
        </section>
      ))}
    </div>
  );
}

function BracketMatch({ match, onPlay }) {
  if (match.isBye)
    return (
      <div className="bracket-match bye">
        <p className="side won"><span>{match.playerA.displayName}</span></p>
        <p className="side muted"><span>Goes straight through</span></p>
      </div>
    );

  const side = (player, score) => (
    <p className={`side ${player && player.id === match.winnerId ? 'won' : ''} ${player ? '' : 'muted'}`}>
      <span>{player?.displayName ?? 'To be decided'}</span>
      {score !== null && <span className="score">{score}</span>}
    </p>
  );

  return (
    <div className={`bracket-match ${match.winnerId ? 'done' : ''}`}>
      {side(match.playerA, match.scoreA)}
      {side(match.playerB, match.scoreB)}
      {isPlayable(match) && (
        <button type="button" onClick={() => onPlay(match)}>Enter result</button>
      )}
    </div>
  );
}
