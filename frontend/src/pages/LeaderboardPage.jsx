import { Link, useSearchParams } from 'react-router';
import KingOfTheMonth from '../components/KingOfTheMonth.jsx';
import LeaderboardTable from '../components/LeaderboardTable.jsx';
import MatchFeed from '../components/MatchFeed.jsx';
import ScoreTrack from '../components/ScoreTrack.jsx';
import { useAuth } from '../context/AuthContext.jsx';
import { useApi } from '../hooks/useApi.js';
import { useGroup } from '../hooks/useGroup.js';

export default function LeaderboardPage() {
  const { group, versions } = useGroup();
  const { user } = useAuth();
  // The chosen game is part of the URL, so a leaderboard can be shared and survives a reload.
  const [params, setParams] = useSearchParams();
  const gameId = params.get('game') ?? '';
  const filter = gameId ? `gameId=${gameId}` : '';

  const { data: rows, error } = useApi(`/groups/${group.id}/stats/leaderboard?${filter}`, versions.matches);
  const { data: matches } = useApi(`/groups/${group.id}/matches?take=6&${filter}`, versions.matches);

  if (group.games.length === 0)
    return (
      <div className="panel">
        <h2>Add your first game</h2>
        <p>The group needs at least one game before you can log a match.</p>
        <Link className="button" to="info">Add a game</Link>
      </div>
    );

  return (
    <>
      <div className="chips" role="group" aria-label="Choose leaderboard">
        {[{ id: '', name: 'All games' }, ...group.games].map((game) => (
          <button
            key={game.id}
            type="button"
            className="chip"
            aria-pressed={game.id === gameId}
            onClick={() => setParams(game.id ? { game: game.id } : {}, { replace: true })}
          >
            {game.name}
          </button>
        ))}
      </div>

      {error && <p className="error" role="alert">{error.message}</p>}
      {rows?.length === 0 && <p>No matches yet. Log the first one and the pawns will start moving.</p>}
      {rows?.length > 0 && <ScoreTrack rows={rows} members={group.members} />}

      <div className="main-and-side">
        <section>
          {rows?.length > 0 && (
            <>
              <LeaderboardTable rows={rows} members={group.members} currentUserId={user.id} />
              {!gameId && (
                <p className="muted small">
                  Elo for all games is the average across games, weighted by how many matches each player has played.
                </p>
              )}
            </>
          )}
        </section>
        <aside>
          <KingOfTheMonth groupId={group.id} version={versions.matches} />
          <h2>Latest matches</h2>
          {matches && <MatchFeed matches={matches} />}
        </aside>
      </div>
    </>
  );
}
