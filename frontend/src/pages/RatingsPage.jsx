import { useSearchParams } from 'react-router';
import RatingChart from '../components/RatingChart.jsx';
import { useAuth } from '../context/AuthContext.jsx';
import { useApi } from '../hooks/useApi.js';
import { useGroup } from '../hooks/useGroup.js';
import { formatChange, formatDateTime } from '../lib/format.js';

export default function RatingsPage() {
  const { group, versions } = useGroup();
  const { user } = useAuth();
  const [params, setParams] = useSearchParams();
  const playerId = params.get('player') ?? user.id;
  const { data: history, error } = useApi(
    `/groups/${group.id}/stats/rating-history?playerId=${playerId}`, versions.matches);

  return (
    <>
      <label className="inline-field">
        Player
        <select value={playerId} onChange={(e) => setParams({ player: e.target.value }, { replace: true })}>
          {group.members.map((m) => (
            <option key={m.id} value={m.id}>{m.displayName}</option>
          ))}
        </select>
      </label>
      {error && <p className="error" role="alert">{error.message}</p>}
      {history?.length === 0 && <p>This player has not played a match yet.</p>}
      {history?.length > 0 && (
        <>
          <RatingChart history={history} games={group.games} />
          <h2>Latest changes</h2>
          <div className="table-scroll">
            <table>
              <thead>
                <tr>
                  <th scope="col">Played</th>
                  <th scope="col">Game</th>
                  <th scope="col" className="num">Change</th>
                  <th scope="col" className="num">Elo after</th>
                </tr>
              </thead>
              <tbody>
                {history.slice(-12).reverse().map((point) => (
                  <tr key={point.matchId}>
                    <td>{formatDateTime(point.playedAt)}</td>
                    <td>{point.gameName}</td>
                    <td className="num">{formatChange(point.change)}</td>
                    <td className="num strong">{point.rating}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </>
  );
}
