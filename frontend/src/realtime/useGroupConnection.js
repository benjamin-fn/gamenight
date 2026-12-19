import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { useEffect, useEffectEvent, useState } from 'react';
import { useAuth } from '../context/AuthContext.jsx';

const retryDelay = (attempt) => Math.min(1000 * 2 ** attempt, 30_000);

/**
 * Keeps a SignalR connection open while a group is on screen.
 *
 * `onEvent(name, payload)` is called for every event from the server. The events only say what changed. The
 * pages then load fresh data through the normal API. `onResync` is called after a lost connection is back,
 * since events sent in the meantime are gone and everything on screen may be out of date.
 *
 * @returns {'connecting' | 'live' | 'reconnecting'} the state of the connection
 */
export function useGroupConnection(groupId, { onEvent, onResync }) {
  const { token } = useAuth();
  const [status, setStatus] = useState('connecting');

  // Always calls the newest handlers, without reconnecting each time the component renders.
  const handleEvent = useEffectEvent(onEvent);
  const handleResync = useEffectEvent(onResync);

  useEffect(() => {
    let stopped = false;
    let retryTimer;

    const connection = new HubConnectionBuilder()
      // Browsers cannot set headers on a WebSocket, so the client sends the token in the query string.
      .withUrl('/hubs/group', { accessTokenFactory: () => token })
      .withAutomaticReconnect({ nextRetryDelayInMilliseconds: (context) => retryDelay(context.previousRetryCount) })
      .configureLogging(LogLevel.None)
      .build();

    for (const name of ['MatchLogged', 'TournamentUpdated', 'GroupChanged'])
      connection.on(name, (payload) => handleEvent(name, payload));

    // The server ties group membership to the connection id. A reconnect gives a new id, so join again.
    const join = () => connection.invoke('JoinGroup', groupId);

    connection.onreconnecting(() => !stopped && setStatus('reconnecting'));
    connection.onreconnected(async () => {
      await join();
      setStatus('live');
      handleResync();
    });

    // Automatic reconnect only covers connections that have been open once, not a failed first attempt.
    const start = async (attempt) => {
      try {
        await connection.start();
        await join();
        if (stopped) return;
        setStatus('live');
        // Something may have happened between loading the page and joining the group.
        handleResync();
      } catch {
        if (stopped) return;
        setStatus('reconnecting');
        await connection.stop();
        retryTimer = setTimeout(() => start(attempt + 1), retryDelay(attempt));
      }
    };
    const started = start(0);

    return () => {
      stopped = true;
      clearTimeout(retryTimer);
      // Stopping in the middle of a handshake logs an error in the browser, so let it finish first.
      started.then(() => connection.stop());
    };
  }, [groupId, token]);

  return status;
}
