import { useApi } from '../hooks/useApi.js';
import { count, formatMonth } from '../lib/format.js';

/** Most wins in the current month, across all games. */
export default function KingOfTheMonth({ groupId, version }) {
  const { data } = useApi(`/groups/${groupId}/stats/king-of-the-month`, version);
  if (!data) return null;

  const kings = data.filter((row) => row.rank === 1);
  const others = data.filter((row) => row.rank > 1).slice(0, 3);

  return (
    <section className="king" aria-labelledby="king-title">
      <svg viewBox="0 0 48 32" width="48" height="32" aria-hidden="true">
        <path d="M4 28 2 8l11 8L24 3l11 13 11-8-2 20z" fill="currentColor" />
      </svg>
      <h2 id="king-title">King of {formatMonth(new Date())}</h2>
      {kings.length === 0 ? (
        <p>Nobody has won a match this month yet. The crown is free.</p>
      ) : (
        <>
          <p className="king-name">{kings.map((k) => k.displayName).join(' and ')}</p>
          <p>
            {count(kings[0].wins, 'win')} in {count(kings[0].matches, 'match')}
          </p>
          {others.length > 0 && (
            <ol className="king-others" start={others[0].rank}>
              {others.map((row) => (
                <li key={row.userId} value={row.rank}>
                  {row.displayName}, {count(row.wins, 'win')}
                </li>
              ))}
            </ol>
          )}
        </>
      )}
    </section>
  );
}
