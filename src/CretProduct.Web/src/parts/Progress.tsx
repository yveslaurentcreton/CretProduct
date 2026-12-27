import { useEffect, useState } from 'react';
import type { LookupDocument } from '../api';

const steps = [
  { key: 'identify', name: 'Identify the product' },
  { key: 'specify', name: 'Read the pages' },
  { key: 'check', name: 'Check the answer' },
] as const;

export function Progress({ document }: { document: LookupDocument }) {
  const [seconds, setSeconds] = useState(0);
  useEffect(() => {
    const started = Date.now();
    const timer = setInterval(() => setSeconds(Math.floor((Date.now() - started) / 1000)), 1000);
    return () => clearInterval(timer);
  }, []);

  const current = steps.findIndex((step) => step.key === document.progress?.step);
  const searches = document.progress?.searches ?? 0;
  return (
    <section className="progress" aria-label={`Looking up ${document.query}`}>
      <h1>{document.query}</h1>
      <ol>
        {steps.map((step, index) => (
          <li key={step.key} className={index < current ? 'done' : index === current ? 'current' : undefined} aria-current={index === current ? 'step' : undefined}>
            {step.name}
          </li>
        ))}
      </ol>
      <p className="quiet">
        {document.status === 'queued' ? 'Waiting' : `${searches} ${searches === 1 ? 'search' : 'searches'}`} · {seconds} s
      </p>
    </section>
  );
}
