import { useState } from 'react';
import { Link, Navigate, useLocation } from 'react-router';
import Pawn from '../components/Pawn.jsx';
import { useAuth } from '../context/AuthContext.jsx';

/** Login and registration. They share everything except one field and the texts. */
export default function AuthPage({ mode }) {
  const { user, authenticate } = useAuth();
  const location = useLocation();
  const [error, setError] = useState(null);
  const [busy, setBusy] = useState(false);
  const isLogin = mode === 'login';

  if (user) return <Navigate to={location.state?.from ?? '/'} replace />;

  async function submit(event) {
    event.preventDefault();
    const fields = Object.fromEntries(new FormData(event.target));
    setBusy(true);
    setError(null);
    try {
      await authenticate(mode, fields);
    } catch (e) {
      setError(e.message);
      setBusy(false);
    }
  }

  return (
    <main className="auth">
      <div className="auth-board">
        <p className="wordmark">GameNight</p>
        <h1>Settle who is actually best at FIFA.</h1>
        <p>Log who won. Everyone in the group sees the leaderboard move.</p>
        <div className="auth-pawns" aria-hidden="true">
          <Pawn color="#257de0" size={52} />
          <Pawn color="#f47230" size={52} />
          <Pawn color="#f2a600" size={52} />
          <Pawn color="#ee7fac" size={52} />
        </div>
      </div>
      <form className="auth-form" onSubmit={submit}>
        <h2>{isLogin ? 'Log in' : 'Create account'}</h2>
        {!isLogin && (
          <label>
            Name
            <input name="displayName" autoComplete="nickname" required minLength={2} maxLength={40} />
          </label>
        )}
        <label>
          Email
          <input name="email" type="email" autoComplete="email" required maxLength={200} />
        </label>
        <label>
          Password
          <input
            name="password"
            type="password"
            autoComplete={isLogin ? 'current-password' : 'new-password'}
            required
            minLength={isLogin ? undefined : 8}
            maxLength={100}
          />
          {!isLogin && <span className="muted small">At least 8 characters</span>}
        </label>
        {error && <p className="error" role="alert">{error}</p>}
        <button type="submit" disabled={busy}>{isLogin ? 'Log in' : 'Create account'}</button>
        <p>
          {isLogin ? 'New here? ' : 'Already have an account? '}
          <Link to={isLogin ? '/register' : '/login'} state={location.state}>
            {isLogin ? 'Create an account' : 'Log in'}
          </Link>
        </p>
      </form>
    </main>
  );
}
