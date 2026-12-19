import { useState } from 'react';
import Pawn from '../components/Pawn.jsx';
import { useAuth } from '../context/AuthContext.jsx';
import { useGroup } from '../hooks/useGroup.js';
import { colorFor } from '../lib/format.js';

export default function GroupInfoPage() {
  const { group } = useGroup();
  const [copied, setCopied] = useState(false);

  async function copy() {
    await navigator.clipboard.writeText(group.inviteCode);
    setCopied(true);
  }

  return (
    <div className="two-columns">
      <section className="panel">
        <h2>Members</h2>
        <ul className="plain">
          {group.members.map((member) => (
            <li key={member.id}>
              <span className="player">
                <Pawn color={colorFor(group.members, member.id)} size={22} />
                {member.displayName}
              </span>
            </li>
          ))}
        </ul>
        <h2>Invite friends</h2>
        <p>They create an account, choose Join a group and enter this code.</p>
        <p className="invite">
          <code>{group.inviteCode}</code>
          {/* The clipboard API only exists on HTTPS and localhost. The code can still be copied by hand. */}
          {navigator.clipboard && (
            <button type="button" className="quiet" onClick={copy}>{copied ? 'Copied' : 'Copy code'}</button>
          )}
        </p>
      </section>
      <section className="panel">
        <h2>Games</h2>
        <ul className="plain">
          {group.games.map((game) => (
            <li key={game.id}>
              {game.name} <span className="muted">{game.type === 'OneVsOne' ? '1v1' : 'Multiplayer'}</span>
            </li>
          ))}
        </ul>
        <AddGameForm groupId={group.id} />
      </section>
    </div>
  );
}

function AddGameForm({ groupId }) {
  const { api } = useAuth();
  const [error, setError] = useState(null);

  async function add(event) {
    event.preventDefault();
    const form = event.target;
    setError(null);
    try {
      await api(`/groups/${groupId}/games`, { method: 'POST', body: Object.fromEntries(new FormData(form)) });
      form.reset();
    } catch (e) {
      setError(e.message);
    }
  }

  return (
    <form onSubmit={add}>
      <h2>Add a game</h2>
      <label>
        Name
        <input name="name" required maxLength={60} autoComplete="off" />
      </label>
      <fieldset>
        <legend>Type</legend>
        <div className="chips">
          <label className="chip"><input type="radio" name="type" value="OneVsOne" defaultChecked />1v1</label>
          <label className="chip"><input type="radio" name="type" value="Multiplayer" />Multiplayer with placements</label>
        </div>
      </fieldset>
      {error && <p className="error" role="alert">{error}</p>}
      <button type="submit">Add game</button>
    </form>
  );
}
