import { useState } from 'react';
import { Link, useParams } from 'react-router';
import Bracket from '../components/Bracket.jsx';
import Dialog from '../components/Dialog.jsx';
import DuelFields, { emptyDuel } from '../components/DuelFields.jsx';
import { useAuth } from '../context/AuthContext.jsx';
import { useApi } from '../hooks/useApi.js';
import { useGroup } from '../hooks/useGroup.js';
import { parseScore } from '../lib/placements.js';

export default function TournamentPage() {
  const { group, versions } = useGroup();
  const { tournamentId } = useParams();
  const [playing, setPlaying] = useState(null);
  const path = `/groups/${group.id}/tournaments/${tournamentId}`;
  const { data: tournament, error } = useApi(path, versions.tournaments);

  if (error && !tournament) return <p className="error" role="alert">{error.message}</p>;
  if (!tournament) return null;

  return (
    <>
      <Link to=".." relative="path">All tournaments</Link>
      <h2 className="tournament-title">{tournament.name}</h2>
      <p>
        {tournament.gameName}.{' '}
        {tournament.winner ? <strong>{tournament.winner.displayName} won the tournament.</strong> : 'Still being played.'}
      </p>
      <Bracket tournament={tournament} onPlay={setPlaying} />
      {playing && <ResultDialog path={path} match={playing} onClose={() => setPlaying(null)} />}
    </>
  );
}

function ResultDialog({ path, match, onClose }) {
  const { api } = useAuth();
  const [duel, setDuel] = useState({ ...emptyDuel, playerA: match.playerA.id, playerB: match.playerB.id });
  const [error, setError] = useState(null);
  const [saving, setSaving] = useState(false);

  async function save(event) {
    event.preventDefault();
    setSaving(true);
    setError(null);
    try {
      await api(`${path}/matches/${match.id}/result`, {
        method: 'POST',
        body: {
          winnerId: duel.result === 'a' ? match.playerA.id : match.playerB.id,
          scoreA: parseScore(duel.scoreA),
          scoreB: parseScore(duel.scoreB),
        },
      });
      onClose();
    } catch (e) {
      setError(e.message);
      setSaving(false);
    }
  }

  return (
    <Dialog title="Enter result" onClose={onClose}>
      <form onSubmit={save}>
        <DuelFields value={duel} onChange={setDuel} members={[match.playerA, match.playerB]} fixedPlayers />
        {error && <p className="error" role="alert">{error}</p>}
        <button type="submit" disabled={!duel.result || saving}>Save result</button>
      </form>
    </Dialog>
  );
}
