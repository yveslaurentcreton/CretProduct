import { useSyncExternalStore } from 'react';

// Which screen is open stands in the address, so a result can be reloaded, bookmarked and shared.
export function navigate(path: string): void {
  window.history.pushState(null, '', path);
  window.dispatchEvent(new PopStateEvent('popstate'));
}

export function useAddress(): URL {
  const address = useSyncExternalStore(subscribe, () => window.location.href);
  return new URL(address);
}

function subscribe(listener: () => void): () => void {
  window.addEventListener('popstate', listener);
  return () => window.removeEventListener('popstate', listener);
}
