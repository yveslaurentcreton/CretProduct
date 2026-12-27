export type LookupStatus = 'queued' | 'running' | 'found' | 'uncertain' | 'notFound' | 'failed';
export type Doubt = 'codeNotSeen' | 'oneSource' | 'severalMatches';
export type Certainty = 'confirmed' | 'single' | 'disputed' | 'corrected';
export type Value = string | number | boolean;

export interface Deviation {
  value: Value;
  sources: number[];
}

export interface Attribute {
  key: string;
  value: Value | null;
  unit: string | null;
  certainty: Certainty | null;
  sources: number[];
  deviations: Deviation[];
}

export interface Source {
  id: number;
  url: string;
  title: string;
  kind: 'manufacturer' | 'shop' | 'database' | 'other';
  code: 'seen' | 'reported' | 'no';
}

// What the question may mean when it fits several versions. ProductId is set when that version is stored already.
export interface Version {
  name: string;
  mpn: string | null;
  ean: string | null;
  query: string;
  productId: string | null;
}

// What is visible on a cover. Null for other pictures. Source is null for a picture that someone added.
export interface Picture {
  url: string;
  width: number;
  height: number;
  source: number | null;
  view: 'front' | 'box' | null;
  version: 'same' | 'unclear' | 'different' | null;
  seen: string | null;
  chosen: boolean;
}

export interface LookupDocument {
  id: string;
  status: LookupStatus;
  query: string;
  fromStorage: boolean;
  progress: { step: 'identify' | 'specify' | 'check' | 'cover'; searches: number } | null;
  doubts: Doubt[];
  error: string | null;
  product: {
    id: string;
    type: string;
    name: string;
    brand: string;
    model: string;
    mpn: string | null;
    eans: string[];
  } | null;
  versions: Version[];
  attributes: Attribute[];
  images: Picture[];
  sources: Source[];
  run: {
    provider: string;
    model: string;
    finishedAt: string;
    durationMs: number;
    usage: { inputTokens: number; outputTokens: number; searches: number };
  } | null;
}

export interface ProductListItem {
  id: string;
  type: string;
  name: string;
  brand: string;
  mpn: string | null;
  eans: string[];
  status: LookupStatus;
  imageUrl: string | null;
  updatedAt: string;
}

export interface AttributeDefinition {
  key: string;
  label: string;
  group: string;
  form: 'text' | 'number' | 'yesNo' | 'choice' | 'resolution' | 'date';
  unit: string | null;
  options: string[];
}

export interface ProductType {
  key: string;
  name: string;
  labels: { brand: string | null; model: string; partNumber: string };
  attributes: AttributeDefinition[];
}

export interface Provider {
  id: string;
  name: string;
  kind: ProviderKind;
  address: string | null;
  model: string;
  effort: ProviderEffort;
  isFast: boolean;
  hasKey: boolean;
  isDefault: boolean;
}

export type ProviderKind = 'openAi' | 'claude' | 'codex';
export type ProviderEffort = 'low' | 'medium' | 'high';

export interface ProviderInput {
  name: string;
  kind: ProviderKind;
  address: string;
  model: string;
  effort: ProviderEffort;
  isFast: boolean;
  key: string;
}

export interface ProviderTest {
  succeeded: boolean;
  error: string | null;
  durationMs: number;
  usage: { inputTokens: number; outputTokens: number; searches: number };
}

// Address and code are there while it waits for someone to confirm the code on that page.
export interface CodexLogin {
  state: 'signedOut' | 'waiting' | 'signedIn';
  address: string | null;
  code: string | null;
  error: string | null;
}

export interface About {
  name: string;
  version: string;
  lookupsToday: number;
  maximumPerDay: number;
  providerKinds: ProviderKind[];
}

export class ApiError extends Error {}

export const api = {
  about: () => request<About>('GET', '/api/about'),
  productTypes: () => request<ProductType[]>('GET', '/api/product-types'),
  startLookup: (query: string, type: string, providerId: string, refresh = false) =>
    request<LookupDocument>('POST', '/api/lookups', { query, type: type || null, providerId: providerId || null, refresh }),
  lookup: (id: string) => request<LookupDocument>('GET', `/api/lookups/${id}`),
  products: () => request<ProductListItem[]>('GET', '/api/products'),
  product: (id: string) => request<LookupDocument>('GET', `/api/products/${id}`),
  correct: (productId: string, key: string, value: Value) =>
    request<LookupDocument>('PUT', `/api/products/${productId}/corrections/${key}`, { value }),
  removeCorrection: (productId: string, key: string) =>
    request<LookupDocument>('DELETE', `/api/products/${productId}/corrections/${key}`),
  chooseImage: (productId: string, address: string) => request<LookupDocument>('PUT', `/api/products/${productId}/image`, { address }),
  removeChosenImage: (productId: string) => request<LookupDocument>('DELETE', `/api/products/${productId}/image`),
  providers: () => request<Provider[]>('GET', '/api/providers'),
  addProvider: (provider: ProviderInput) => request<Provider>('POST', '/api/providers', provider),
  changeProvider: (id: string, provider: ProviderInput) => request<Provider>('PUT', `/api/providers/${id}`, provider),
  removeProvider: (id: string) => request<undefined>('DELETE', `/api/providers/${id}`),
  setDefaultProvider: (id: string) => request<undefined>('PUT', '/api/providers/default', { id }),
  codexLogin: () => request<CodexLogin>('GET', '/api/codex/login'),
  startCodexLogin: () => request<CodexLogin>('POST', '/api/codex/login'),
  testProvider: (id: string) => request<ProviderTest>('POST', `/api/providers/${id}/test`),
};

async function request<T>(method: string, url: string, body?: unknown): Promise<T> {
  const response = await fetch(url, {
    method,
    headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  }).catch(() => {
    throw new ApiError('The service cannot be reached.');
  });
  if (!response.ok) {
    throw new ApiError(await reasonOf(response));
  }

  return (response.status === 204 ? undefined : await response.json()) as T;
}

async function reasonOf(response: Response): Promise<string> {
  const problem = (await response.json().catch(() => ({}))) as { detail?: string; errors?: Record<string, string[]> };
  const errors = Object.values(problem.errors ?? {}).flat();
  return errors.length > 0 ? errors.join(' ') : (problem.detail ?? `The service answered with HTTP ${response.status}.`);
}
