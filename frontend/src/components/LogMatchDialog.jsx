import { useState } from 'react';
import { useAuth } from '../context/AuthContext.jsx';
import { toPlacements } from '../lib/placements.js';
import Dialog from './Dialog.jsx';
import DuelFields, { emptyDuel, toDuelParticipants } from './DuelFields.jsx';

/** Logs a match. The form follows the type of the game. */
export default function LogMatchDialog({ group, initialGameId, onClose }) {
  const { api, user } = useAuth();
  const [gameId, setGameId] = useState(
    (group.games.find((g) => g.id === initialGameId) ?? group.games[0]).id,
  );
  const [duel, setDuel] = useState({ ...emptyDuel, playerA: user.id });
  const [order, setOrder] = useState([]);
  const [error, setError] = useState(null);
  const [saving, setSaving] = useState(false);

  const isDuel = group.games.find((g) => g.id === gameId).type === 'OneVsOne';
  const participants = isDuel ? toDuelParticipants(duel) : order.length >= 2 ? toPlacements(order) : null;

  async function save(event) {
    event.preventDefault();
    setSaving(true);
    setError(null);
    try {
      await api(`/groups/${group.id}/matches`, { method: 'POST', body: { gameId, participants } });
      // Nothing to refresh here: the server tells everyone in the group, including this browser.
      onClose();
    } catch (e) {
      setError(e.message);
      setSaving(false);
    }
  }

  return (
    <Dialog title="Log match" onClose={onClose}>
      <form onSubmit={save}>
        <label>
          Game
          <select value={gameId} onChange={(e) => setGameId(e.target.value)}>
            {group.games.map((game) => (
              <option key={game.id} value={game.id}>{game.name}</option>
            ))}
          </select>
        </label>

        {isDuel ? (
          <DuelFields value={duel} onChange={setDuel} members={group.members} allowDraw />
        ) : (
          <FinishingOrder order={order} onChange={setOrder} members={group.members} />
        )}

        {error && <p className="error" role="alert">{error}</p>}
        <button type="submit" disabled={!participants || saving}>Log match</button>
        <p className="muted small">A logged match cannot be changed, so check the result first.</p>
      </form>
    </Dialog>
  );
}

/** Tapping the names in finishing order is quicker than typing a placement for every player. */
function FinishingOrder({ order, onChange, members }) {
  const waiting = members.filter((m) => !order.some((o) => o.userId === m.id));
  const placements = toPlacements(order);
  const nameOf = (id) => members.find((m) => m.id === id).displayName;

  return (
    <fieldset>
      <legend>Tap the players in the order they finished</legend>
      {order.length > 0 && (
        <ol className="order">
          {order.map((entry, index) => (
            <li key={entry.userId}>
              <span className="place">{placements[index].placement}</span>
              <span className="name">{nameOf(entry.userId)}</span>
              {index > 0 && (
                <label className="check">
                  <input
                    type="checkbox"
                    checked={Boolean(entry.tied)}
                    onChange={(e) =>
                      onChange(order.map((o) => (o === entry ? { ...o, tied: e.target.checked } : o)))
                    }
                  />
                  Tied with above
                </label>
              )}
              <button
                type="button"
                className="quiet"
                aria-label={`Remove ${nameOf(entry.userId)}`}
                onClick={() => onChange(order.filter((o) => o !== entry))}
              >
                Remove
              </button>
            </li>
          ))}
        </ol>
      )}
      <div className="chips">
        {waiting.map((member) => (
          <button
            key={member.id}
            type="button"
            className="chip"
            onClick={() => onChange([...order, { userId: member.id, tied: false }])}
          >
            {member.displayName}
          </button>
        ))}
      </div>
    </fieldset>
  );
}
