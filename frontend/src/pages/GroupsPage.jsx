import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import Header from '../components/Header.jsx';
import { useAuth } from '../context/AuthContext.jsx';
import { useApi } from '../hooks/useApi.js';
import { count } from '../lib/format.js';

export default function GroupsPage() {
  const { data: groups, error } = useApi('/groups');

  return (
    <>
      <Header />
      <main className="page">
        <h1>Your groups</h1>
        {error && <p className="error" role="alert">{error.message}</p>}
        {groups?.length === 0 && <p>Create a group for your friends, or join one with an invite code.</p>}
        {groups?.length > 0 && (
          <ul className="group-list">
            {groups.map((group) => (
              <li key={group.id}>
                <Link to={`/groups/${group.id}`}>{group.name}</Link>
                <span className="muted">
                  {count(group.memberCount, 'member')}, {count(group.gameCount, 'game')}
                </span>
              </li>
            ))}
          </ul>
        )}
        <div className="two-columns">
          <GroupForm path="/groups" field="name" label="Group name" title="Create a group" button="Create group" maxLength={60} />
          <GroupForm path="/groups/join" field="inviteCode" label="Invite code" title="Join a group" button="Join group" maxLength={12} />
        </div>
      </main>
    </>
  );
}

/** Creating and joining are the same form with different words. Both end up in the group. */
function GroupForm({ path, field, label, title, button, maxLength }) {
  const { api } = useAuth();
  const navigate = useNavigate();
  const [error, setError] = useState(null);

  async function submit(event) {
    event.preventDefault();
    setError(null);
    try {
      const group = await api(path, { method: 'POST', body: Object.fromEntries(new FormData(event.target)) });
      navigate(`/groups/${group.id}`);
    } catch (e) {
      setError(e.message);
    }
  }

  return (
    <form className="panel" onSubmit={submit}>
      <h2>{title}</h2>
      <label>
        {label}
        <input name={field} required maxLength={maxLength} autoComplete="off" />
      </label>
      {error && <p className="error" role="alert">{error}</p>}
      <button type="submit">{button}</button>
    </form>
  );
}
