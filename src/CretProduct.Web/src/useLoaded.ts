import { useCallback, useEffect, useState } from 'react';
import { ApiError } from './api';

interface Loaded<T> {
  data: T | undefined;
  error: string | undefined;
  reload: () => void;
}

// Loads when the screen opens. "load" has to be a stable function.
export function useLoaded<T>(load: () => Promise<T>): Loaded<T> {
  const [data, setData] = useState<T>();
  const [error, setError] = useState<string>();
  const [round, setRound] = useState(0);

  useEffect(() => {
    let isCurrent = true;
    load().then(
      (loaded) => {
        if (isCurrent) {
          setData(loaded);
          setError(undefined);
        }
      },
      (reason: unknown) => {
        if (isCurrent) {
          setError(messageOf(reason));
        }
      },
    );
    return () => {
      isCurrent = false;
    };
  }, [load, round]);

  return { data, error, reload: useCallback(() => setRound((previous) => previous + 1), []) };
}

export function messageOf(reason: unknown): string {
  return reason instanceof ApiError ? reason.message : 'Something went wrong.';
}
