import { useEffect, useState } from 'react';
import { api, type CodexLogin } from '../api';
import { siteOf } from '../format';
import { messageOf } from '../useLoaded';
import { Notice } from './Notice';

const pollInterval = 2000;

// The login belongs to the service, so every Codex provider uses the same one.
export function CodexSignIn() {
  const [login, setLogin] = useState<CodexLogin>();
  const [error, setError] = useState<string>();
  const [isStarting, setIsStarting] = useState(false);

  useEffect(() => {
    if (login !== undefined && login.state !== 'waiting') {
      return undefined;
    }

    const timer = setTimeout(
      () => {
        api.codexLogin().then(setLogin, (reason: unknown) => setError(messageOf(reason)));
      },
      login === undefined ? 0 : pollInterval,
    );
    return () => clearTimeout(timer);
  }, [login]);

  const start = async () => {
    setIsStarting(true);
    setError(undefined);
    try {
      setLogin(await api.startCodexLogin());
    } catch (reason) {
      setError(messageOf(reason));
    } finally {
      setIsStarting(false);
    }
  };

  const problem = error ?? login?.error;
  return (
    <div className="sign-in">
      {login?.state === 'waiting' && login.address && (
        <p className="notice plain" role="status">
          Open{' '}
          <a href={login.address} target="_blank" rel="noreferrer">
            {siteOf(login.address)}
          </a>
          , sign in to ChatGPT and enter <strong className="one-time-code">{login.code}</strong>
        </p>
      )}
      {login?.state === 'signedIn' && <span className="quiet">Signed in to ChatGPT</span>}
      {login?.state === 'signedOut' && <Notice tone="doubt">Not signed in to ChatGPT yet.</Notice>}
      {login && login.state !== 'waiting' && (
        <button type="button" className={login.state === 'signedOut' ? 'primary' : undefined} onClick={() => void start()} disabled={isStarting}>
          {login.state === 'signedOut' ? 'Sign in' : 'Sign in again'}
        </button>
      )}
      {problem && <Notice tone="bad">{problem}</Notice>}
    </div>
  );
}
