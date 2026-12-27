import type { Attribute, AttributeDefinition, Certainty, Doubt, LookupStatus, Source, Value } from './api';

const numbers = new Intl.NumberFormat('en', { maximumFractionDigits: 2, useGrouping: false });
const moments = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeStyle: 'short' });
const days = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeZone: 'UTC' });
const months = new Intl.DateTimeFormat('en-GB', { month: 'short', year: 'numeric', timeZone: 'UTC' });

export const statusNames: Record<LookupStatus, string> = {
  queued: 'Waiting',
  running: 'Running',
  found: 'Found',
  uncertain: 'Uncertain',
  notFound: 'Not found',
  failed: 'Failed',
};

export const doubtNames: Record<Doubt, string> = {
  codeNotSeen: 'Code not seen on a page',
  oneSource: 'Mostly one source',
  severalMatches: 'Fits several versions',
};

export const certaintyNames: Record<Certainty, string> = {
  confirmed: 'Confirmed',
  single: 'One source',
  disputed: 'Disputed',
  corrected: 'By hand',
};

export const kindNames: Record<Source['kind'], string> = {
  manufacturer: 'Manufacturer',
  shop: 'Shop',
  database: 'Database',
  other: 'Other',
};

export const codeNames: Record<Source['code'], string> = {
  seen: 'Code seen',
  reported: 'Code reported',
  no: '',
};

export const formNames: Record<AttributeDefinition['form'], string> = {
  text: 'Text',
  number: 'Number',
  yesNo: 'Yes or no',
  choice: 'Choice',
  resolution: 'Width x height',
  date: 'Date',
};

export function formatValue(value: Value | null, { form, unit }: Pick<AttributeDefinition, 'form' | 'unit'>): string {
  if (value === null) {
    return '–';
  }

  if (typeof value === 'boolean') {
    return value ? 'Yes' : 'No';
  }

  if (typeof value === 'string') {
    return form === 'date' ? formatDate(value) : value;
  }

  if (unit === 'GB' && value >= 1000) {
    return `${numbers.format(value / 1000)} TB`;
  }

  return unit === 'kg' && value < 1 ? `${numbers.format(value * 1000)} g` : [numbers.format(value), unit].filter(Boolean).join(' ');
}

// A page may give no more than the year or the month.
function formatDate(date: string): string {
  const [, month, day] = date.split('-');
  return month === undefined ? date : (day === undefined ? months : days).format(new Date(date));
}

export function formatDuration(milliseconds: number): string {
  return `${Math.round(milliseconds / 1000)} s`;
}

export function formatCount(count: number): string {
  return count < 1000 ? `${count}` : `${Math.round(count / 1000)}k`;
}

export function formatMoment(moment: string): string {
  return moments.format(new Date(moment));
}

export function siteOf(url: string): string {
  try {
    return new URL(url).hostname.replace(/^www\./, '');
  } catch {
    return url;
  }
}

// Unknown beside a known value is not a difference: nothing says that the two differ.
export function differ(attributes: (Attribute | undefined)[]): boolean {
  const known = attributes.map((attribute) => attribute?.value ?? null).filter((value) => value !== null);
  return new Set(known).size > 1;
}
