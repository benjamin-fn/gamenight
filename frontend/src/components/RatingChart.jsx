import { CartesianGrid, Legend, Line, LineChart, ReferenceLine, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { colorFor, formatDate, formatDateTime } from '../lib/format.js';
import { ratingTicks, toChartRows } from '../lib/ratings.js';

const axisText = { fill: '#56657a', fontSize: 13 };

/** Elo over time, with one line per game. */
export default function RatingChart({ history, games }) {
  const rows = toChartRows(history);
  const ticks = ratingTicks(history.map((point) => point.rating));
  const played = games.filter((game) => history.some((point) => point.gameId === game.id));

  return (
    <div className="chart">
      <ResponsiveContainer width="100%" height={360}>
        <LineChart data={rows} margin={{ top: 8, right: 16, bottom: 0, left: 0 }}>
          <CartesianGrid stroke="#e3e8ed" vertical={false} />
          {/* A numeric axis keeps the real distance between evenings. Categories would space them evenly. */}
          <XAxis
            dataKey="time"
            type="number"
            scale="time"
            domain={['dataMin', 'dataMax']}
            tickFormatter={formatDate}
            tick={axisText}
            tickLine={false}
            axisLine={{ stroke: '#b8c2cd' }}
            minTickGap={48}
          />
          <YAxis
            domain={[ticks[0], ticks.at(-1)]}
            ticks={ticks}
            tick={axisText}
            tickLine={false}
            axisLine={false}
            width={48}
          />
          <ReferenceLine y={1000} stroke="#8593a3" strokeDasharray="4 4" />
          <Tooltip content={<ChartTooltip />} cursor={{ stroke: '#8593a3' }} isAnimationActive={false} />
          <Legend iconType="plainline" formatter={(name) => <span className="legend-text">{name}</span>} />
          {played.map((game) => (
            <Line
              key={game.id}
              // Steps, because a rating only changes when a match is played. Sloping lines would suggest
              // that it drifts in between.
              type="stepAfter"
              dataKey={game.id}
              name={game.name}
              stroke={colorFor(games, game.id)}
              strokeWidth={2}
              dot={false}
              activeDot={{ r: 5, stroke: '#fff', strokeWidth: 2 }}
              isAnimationActive={false}
            />
          ))}
        </LineChart>
      </ResponsiveContainer>
      <p className="muted small">The dashed line is 1000, where everyone starts.</p>
    </div>
  );
}

function ChartTooltip({ active, payload, label }) {
  if (!active || !payload?.length) return null;
  return (
    <div className="tooltip">
      <p>{formatDateTime(label)}</p>
      {payload.toSorted((a, b) => b.value - a.value).map((entry) => (
        <p key={entry.dataKey}>
          <span className="key" style={{ background: entry.color }} />
          <strong>{entry.value}</strong> {entry.name}
        </p>
      ))}
    </div>
  );
}
