import type { LookupStatus } from '../api';
import { statusNames } from '../format';

const tones: Record<LookupStatus, string> = {
  queued: 'plain',
  running: 'plain',
  found: 'good',
  uncertain: 'doubt',
  notFound: 'plain',
  failed: 'bad',
};

export function StatusBadge({ status }: { status: LookupStatus }) {
  return <span className={`badge ${tones[status]}`}>{statusNames[status]}</span>;
}
