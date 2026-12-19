import { lazy, Suspense } from 'react';
import { Navigate, Outlet, Route, Routes, useLocation } from 'react-router';
import { useAuth } from './context/AuthContext.jsx';
import AuthPage from './pages/AuthPage.jsx';
import GroupInfoPage from './pages/GroupInfoPage.jsx';
import GroupLayout from './pages/GroupLayout.jsx';
import GroupsPage from './pages/GroupsPage.jsx';
import HeadToHeadPage from './pages/HeadToHeadPage.jsx';
import LeaderboardPage from './pages/LeaderboardPage.jsx';
import TournamentPage from './pages/TournamentPage.jsx';
import TournamentsPage from './pages/TournamentsPage.jsx';

// The chart library is larger than the rest of the app put together, so only load it on the page that uses it.
const RatingsPage = lazy(() => import('./pages/RatingsPage.jsx'));

/** Sends visitors to the login page and remembers where they were going. */
function RequireLogin() {
  const { user } = useAuth();
  const location = useLocation();
  return user ? <Outlet /> : <Navigate to="/login" state={{ from: location.pathname }} replace />;
}

export default function App() {
  return (
    <Suspense fallback={<p className="page muted">Loading…</p>}>
      <Routes>
        <Route path="/login" element={<AuthPage key="login" mode="login" />} />
        <Route path="/register" element={<AuthPage key="register" mode="register" />} />
        <Route element={<RequireLogin />}>
          <Route path="/" element={<GroupsPage />} />
          <Route path="/groups/:groupId" element={<GroupLayout />}>
            <Route index element={<LeaderboardPage />} />
            <Route path="ratings" element={<RatingsPage />} />
            <Route path="head-to-head" element={<HeadToHeadPage />} />
            <Route path="tournaments" element={<TournamentsPage />} />
            <Route path="tournaments/:tournamentId" element={<TournamentPage />} />
            <Route path="info" element={<GroupInfoPage />} />
          </Route>
        </Route>
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </Suspense>
  );
}
