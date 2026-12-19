import { Link } from 'react-router';
import { colorFor } from '../lib/format.js';
import Pawn from './Pawn.jsx';

export default function LeaderboardTable({ rows, members, currentUserId }) {
  return (
    <div className="table-scroll">
      <table>
        <thead>
          <tr>
            <th scope="col" className="rank">Rank</th>
            <th scope="col">Player</th>
            <th scope="col" className="num">Elo</th>
            <th scope="col" className="num">Won</th>
            <th scope="col" className="num">Drawn</th>
            <th scope="col" className="num">Lost</th>
            <th scope="col" className="num">Streak</th>
            <th scope="col" className="num">Best streak</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.userId} className={row.userId === currentUserId ? 'is-me' : undefined}>
              <td className="rank">{row.rank}</td>
              <td>
                <Link className="player" to={`ratings?player=${row.userId}`}>
                  <Pawn color={colorFor(members, row.userId)} size={22} />
                  {row.displayName}
                </Link>
              </td>
              <td className="num strong">{row.rating}</td>
              <td className="num">{row.wins}</td>
              <td className="num">{row.draws}</td>
              <td className="num">{row.losses}</td>
              <td className="num">
                {row.currentStreak >= 3 ? <span className="hot">{row.currentStreak} in a row</span> : row.currentStreak}
              </td>
              <td className="num">{row.longestStreak}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
