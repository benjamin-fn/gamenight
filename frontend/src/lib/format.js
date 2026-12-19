const dateTime = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' });
const date = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short' });
const month = new Intl.DateTimeFormat('en-GB', { month: 'long' });

export const formatDateTime = (value) => dateTime.format(new Date(value));
export const formatDate = (value) => date.format(new Date(value));
export const formatMonth = (value) => month.format(new Date(value));

/** Uses a real minus sign, which has the same width as the plus. */
export const formatChange = (value) => (value > 0 ? `+${value}` : value < 0 ? `−${-value}` : '±0');

// Checked for colour blindness in this order. A colour belongs to a player or a game, never to a rank, so
// it stays the same when the leaderboard changes.
const COLORS = ['#257de0', '#f47230', '#00b894', '#f2a600', '#ee7fac', '#008a17', '#6a4ce2', '#ec4647'];

export const colorFor = (items, id) => COLORS[Math.max(0, items.findIndex((item) => item.id === id)) % COLORS.length];

export const count = (number, noun) => `${number} ${noun}${number === 1 ? '' : /ch$/.test(noun) ? 'es' : 's'}`;
