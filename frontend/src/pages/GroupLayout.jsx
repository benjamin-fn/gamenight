import { useCallback, useEffect, useState } from 'react';
import { Link, NavLink, Outlet, useParams, useSearchParams } from 'react-router';
import Header from '../components/Header.jsx';
import LogMatchDialog from '../components/LogMatchDialog.jsx';
import { useApi } from '../hooks/useApi.js';
import { useGroupConnection } from '../realtime/useGroupConnection.js';

const STATUS_TEXT = { connecting: 'Connecting', live: 'Live', reconnecting: 'Reconnecting' };

/**
 * The frame around every page in a group. It owns the live connection, so the connection survives moving
 * between the tabs.
 *
 * Live updates: an event from the server increases a counter in `versions`. The counters are passed to
 * useApi, which then loads the data again. Pages never need to know that SignalR exists.
 */
export default function GroupLayout() {
  const { groupId } = useParams();
  const [params] = useSearchParams();
  const [versions, setVersions] = useState({ group: 0, matches: 0, tournaments: 0 });
  const [toast, setToast] = useState(null);
  const [logging, setLogging] = useState(false);
  const { data: group, error } = useApi(`/groups/${groupId}`, versions.group);

  const bump = useCallback(
    (...keys) => setVersions((old) => ({ ...old, ...Object.fromEntries(keys.map((key) => [key, old[key] + 1])) })),
    [],
  );

  const status = useGroupConnection(groupId, {
    onEvent: (name, payload) => {
      if (name === 'MatchLogged') {
        bump('matches');
        setToast(payload.summary);
      }
      if (name === 'TournamentUpdated') bump('tournaments');
      if (name === 'GroupChanged') bump('group');
    },
    onResync: () => bump('group', 'matches', 'tournaments'),
  });

  useEffect(() => {
    if (!toast) return undefined;
    const timer = setTimeout(() => setToast(null), 5000);
    return () => clearTimeout(timer);
  }, [toast]);

  if (error && !group)
    return (
      <>
        <Header />
        <main className="page">
          <h1>{error.status === 404 ? 'You are not in this group' : 'The group could not be loaded'}</h1>
          <p>{error.status === 404 ? 'Ask a member for the invite code.' : error.message}</p>
          <Link to="/">Back to your groups</Link>
        </main>
      </>
    );
  if (!group) return <Header />;

  return (
    <>
      <Header>
        <span className={`live live-${status}`} role="status">{STATUS_TEXT[status]}</span>
      </Header>
      <main className="page">
        <div className="title-row">
          <h1>{group.name}</h1>
          <button type="button" onClick={() => setLogging(true)} disabled={group.games.length === 0}>
            Log match
          </button>
        </div>
        <nav className="tabs" aria-label="Group">
          <NavLink to="." end>Leaderboard</NavLink>
          <NavLink to="ratings">Rating history</NavLink>
          <NavLink to="head-to-head">Head to head</NavLink>
          <NavLink to="tournaments">Tournaments</NavLink>
          <NavLink to="info">Members and games</NavLink>
        </nav>
        <Outlet context={{ group, versions }} />
      </main>
      {/* Starts on the game whose leaderboard is open, which is most likely the one that was just played. */}
      {logging && (
        <LogMatchDialog group={group} initialGameId={params.get('game')} onClose={() => setLogging(false)} />
      )}
      {/* The live region has to exist before its text changes, or screen readers will not announce it. */}
      <div className="toast-area" aria-live="polite">{toast && <p className="toast">{toast}</p>}</div>
    </>
  );
}
