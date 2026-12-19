import { colorFor } from '../lib/format.js';
import { placeOnTrack } from '../lib/ratings.js';
import Pawn from './Pawn.jsx';

/**
 * The leaderboard as a score track from a board game. A table shows the order, but the track also shows the
 * distance: who is running away with it and who is about to be overtaken. When a match is logged the pawns
 * walk to their new squares, which makes the live update easy to notice.
 */
export default function ScoreTrack({ rows, members }) {
  const { squares, pawns, lanes } = placeOnTrack(rows);

  return (
    <div className="track-scroll">
      <div className="track" style={{ '--lanes': lanes }} role="img" aria-label={describe(rows)}>
        {pawns.map((pawn) => (
          <div
            // Keyed by player, so React moves the same element and the CSS transition can animate it.
            key={pawn.userId}
            className="track-pawn"
            style={{ left: `${pawn.position}%`, '--lane': pawn.lane }}
          >
            <span className="track-name">{pawn.displayName}</span>
            <Pawn color={colorFor(members, pawn.userId)} />
          </div>
        ))}
        <div className="track-squares">
          {squares.map((value) => (
            <span key={value}>{value}</span>
          ))}
        </div>
      </div>
    </div>
  );
}

const describe = (rows) => `Score track. ${rows.map((r) => `${r.displayName} ${r.rating}`).join(', ')}.`;
