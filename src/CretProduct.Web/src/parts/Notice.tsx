import type { ReactNode } from 'react';

export function Notice({ tone, children }: { tone: 'bad' | 'doubt' | 'plain'; children: ReactNode }) {
  return (
    <p className={`notice ${tone}`} role={tone === 'bad' ? 'alert' : undefined}>
      {children}
    </p>
  );
}
