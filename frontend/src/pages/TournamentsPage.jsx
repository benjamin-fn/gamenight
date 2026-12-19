import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import Dialog from '../components/Dialog.jsx';
import { useAuth } from '../context/AuthContext.jsx';
import { useApi } from '../hooks/useApi.js';
import { useGroup } from '../hooks/useGroup.js';
import { formatDate } from '../lib/format.js';

export default function TournamentsPage() {
  const { group, versions } = useGroup();
  const [creating, setCreating] = useState(false);
  const { data: tournaments, error } = useApi(`/groups/${group.id}/tournaments`, versions.tournaments);
  const games = group.games.filter((game) => game.type === 'OneVsOne');

  return (
    <>
      <div className="title-row">
        <p>Knockout tournaments in your 1v1 games. Every match counts for Elo.</p>
        <button type="button" onClick={() => setCreating(true)} disabled={games.length === 0 || group.members.length < 2}>
          Create tournament
        </button>
      </div>
      {games.length === 0 && <p>Add a 1v1 game under Members and games to start a tournament.</p>}
      {error && <p className="error" role="alert">{error.message}</p>}
      {tournaments?.length === 0 && games.length > 0 && <p>No tournaments yet.</p>}
      {tournaments?.length > 0 && (
        <ul className="group-list">
          {tournaments.map((t) => (
            <li key={t.id}>
              <Link to={t.id}>{t.name}</Link>
              <span className="muted">
                {t.gameName}, {formatDate(t.createdAt)}.{' '}
                {t.status === 'Completed' ? `Won by ${t.winnerName}` : 'Being played'}
              </span>
            </li>
          ))}
        </ul>
      )}
      {creating && <CreateTournamentDialog group={group} games={games} onClose={() => setCreating(false)} />}
    </>
  );
}

function CreateTournamentDialog({ group, games, onClose }) {
  const { api } = useAuth();
  const navigate = useNavigate();
  const [playerIds, setPlayerIds] = useState(group.members.map((m) => m.id));
  const [error, setError] = useState(null);

  async function create(event) {
    event.preventDefault();
    const form = new FormData(event.target);
    setError(null);
    try {
      const tournament = await api(`/groups/${group.id}/tournaments`, {
        method: 'POST',
        body: { name: form.get('name'), gameId: form.get('gameId'), playerIds },
      });
      navigate(tournament.id);
    } catch (e) {
      setError(e.message);
    }
  }

  return (
    <Dialog title="Create tournament" onClose={onClose}>
      <form onSubmit={create}>
        <label>
          Name
          <input name="name" required minLength={2} maxLength={60} autoComplete="off" />
        </label>
        <label>
          Game
          <select name="gameId">
            {games.map((game) => (
              <option key={game.id} value={game.id}>{game.name}</option>
            ))}
          </select>
        </label>
        <fieldset>
          <legend>Players</legend>
          <div className="chips">
            {group.members.map((member) => (
              <label key={member.id} className="chip">
                <input
                  type="checkbox"
                  checked={playerIds.includes(member.id)}
                  onChange={(e) =>
                    setPlayerIds(
                      e.target.checked ? [...playerIds, member.id] : playerIds.filter((id) => id !== member.id),
                    )
                  }
                />
                {member.displayName}
              </label>
            ))}
          </div>
        </fieldset>
        <p className="muted small">
          Players are seeded by Elo. If the number does not add up, the best players skip the first round.
        </p>
        {error && <p className="error" role="alert">{error}</p>}
        <button type="submit" disabled={playerIds.length < 2 || playerIds.length > 32}>Create tournament</button>
      </form>
    </Dialog>
  );
}
