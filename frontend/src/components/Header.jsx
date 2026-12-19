import { Link } from 'react-router';
import { useAuth } from '../context/AuthContext.jsx';

export default function Header({ children }) {
  const { user, logout } = useAuth();
  return (
    <header className="header">
      <Link to="/" className="wordmark">GameNight</Link>
      {children}
      <div className="header-user">
        <span>{user.displayName}</span>
        <button type="button" className="quiet" onClick={logout}>Log out</button>
      </div>
    </header>
  );
}
