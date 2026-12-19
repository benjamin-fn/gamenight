import { useSearchParams } from 'react-router';
import { useAuth } from '../context/AuthContext.jsx';
import { useApi } from '../hooks/useApi.js';
import { useGroup } from '../hooks/useGroup.js';
import { colorFor, count } from '../lib/format.js';

export default function HeadToHeadPage() {
  const { group, versions } = useGroup();
  const { user } = useAuth();
  const [params, setParams] = useSearchParams();
  const a = params.get('a') ?? user.id;
  const b = params.get('b') ?? group.members.find((m) => m.id !== a)?.id ?? '';
  const { data: rows, error } = useApi(
    b && a !== b ? `/groups/${group.id}/stats/head-to-head?playerA=${a}&playerB=${b}` : null, versions.matches);

  if (group.members.length < 2) return <p>Invite someone first. The code is under Members and games.</p>;

  const nameOf = (id) => group.members.find((m) => m.id === id)?.displayName;
  const sum = (key) => rows.reduce((total, row) => total + row[key], 0);
  const picker = (label, value, other, onPick) => (
    <label>
      {label}
      <select value={value} onChange={(e) => onPick(e.target.value)}>
        {group.members.filter((m) => m.id !== other).map((m) => (
          <option key={m.id} value={m.id}>{m.displayName}</option>
        ))}
      </select>
    </label>
  );

  return (
    <>
      <div className="duel">
        {picker('Player 1', a, b, (id) => setParams({ a: id, b }, { replace: true }))}
        {picker('Player 2', b, a, (id) => setParams({ a, b: id }, { replace: true }))}
      </div>
      {error && <p className="error" role="alert">{error.message}</p>}
      {rows?.length === 0 && <p>{nameOf(a)} and {nameOf(b)} have not met yet.</p>}
      {rows?.length > 0 && (
        <>
          <p className="versus">
            <span>{nameOf(a)}</span>
            <strong>{sum('winsA')}–{sum('winsB')}</strong>
            <span>{nameOf(b)}</span>
          </p>
          <p className="muted center">
            {count(sum('draws'), 'draw')}. In games with more players, the better placement wins.
          </p>
          <ul className="h2h">
            {rows.map((row) => (
              <li key={row.gameId}>
                <strong>{row.gameName}</strong>
                <span className="num">{row.winsA}</span>
                <span
                  className="h2h-bar"
                  role="img"
                  aria-label={`${nameOf(a)} ${row.winsA}, draws ${row.draws}, ${nameOf(b)} ${row.winsB}`}
                >
                  {row.winsA > 0 && <i style={{ flexGrow: row.winsA, background: colorFor(group.members, a) }} />}
                  {row.draws > 0 && <i style={{ flexGrow: row.draws, background: '#c3ccd6' }} title={`${row.draws} drawn`} />}
                  {row.winsB > 0 && <i style={{ flexGrow: row.winsB, background: colorFor(group.members, b) }} />}
                </span>
                <span className="num">{row.winsB}</span>
              </li>
            ))}
          </ul>
        </>
      )}
    </>
  );
}
