import { formatChange, formatDateTime } from '../lib/format.js';

/** The latest matches, with how many Elo points each player won or lost. */
export default function MatchFeed({ matches }) {
  if (matches.length === 0) return <p className="muted">No matches here yet.</p>;

  return (
    <ul className="feed">
      {matches.map((match) => (
        <li key={match.id}>
          <div className="feed-head">
            <strong>{match.gameName}</strong>
            <time dateTime={match.playedAt}>{formatDateTime(match.playedAt)}</time>
          </div>
          <ol>
            {match.participants.map((p) => (
              <li key={p.userId} className={p.placement === 1 ? 'first' : undefined}>
                <span className="place">{p.placement}</span>
                <span className="name">{p.displayName}</span>
                {p.score !== null && <span className="score">{p.score}</span>}
                <span className="change">{formatChange(p.ratingAfter - p.ratingBefore)}</span>
              </li>
            ))}
          </ol>
        </li>
      ))}
    </ul>
  );
}
