import { useEffect, useState } from 'react';
import { useAuth } from '../context/AuthContext.jsx';

/**
 * Loads data from the API, and loads it again whenever `version` changes. The live updates work by
 * increasing that number.
 *
 * Old data stays on screen while new data loads, so a live update never makes the page flash. Pass null as
 * the path to skip loading.
 */
export function useApi(path, version = 0) {
  const { api } = useAuth();
  const [state, setState] = useState({ path: null, data: null, error: null });

  useEffect(() => {
    if (!path) return undefined;

    // Two quick updates can answer in the wrong order. Aborting the first makes sure the newest one wins.
    const controller = new AbortController();
    api(path, { signal: controller.signal })
      .then((data) => setState({ path, data, error: null }))
      .catch((error) => {
        if (error.name !== 'AbortError') setState((old) => ({ path, data: old.path === path ? old.data : null, error }));
      });
    return () => controller.abort();
  }, [api, path, version]);

  // Data for another path, such as the previous game's leaderboard, must not be shown as if it were this one.
  const isCurrent = state.path === path;
  return { data: isCurrent ? state.data : null, error: isCurrent ? state.error : null };
}
