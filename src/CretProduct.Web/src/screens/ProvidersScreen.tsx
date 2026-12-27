import { useState, type SubmitEvent } from 'react';
import { api, type Provider, type ProviderEffort, type ProviderInput, type ProviderKind, type ProviderTest } from '../api';
import { formatDuration } from '../format';
import { CodexSignIn } from '../parts/CodexSignIn';
import { Notice } from '../parts/Notice';
import { messageOf, useLoaded } from '../useLoaded';

// Only a provider with an address can be sent elsewhere, and only Codex signs in without a key.
const kinds: Record<ProviderKind, { name: string; model: string; address?: string; needsKey: boolean; fast?: string }> = {
  openAi: {
    name: 'OpenAI or compatible',
    model: 'gpt-6.1-terra',
    address: 'https://api.openai.com/v1',
    needsKey: true,
    fast: 'Fast. With an API key this costs more.',
  },
  claude: { name: 'Claude API', model: 'claude-opus-5-6', needsKey: true },
  codex: { name: 'Codex with a subscription', model: 'gpt-6.1-terra', needsKey: false, fast: 'Fast. Some models use up the subscription sooner.' },
};

const effortNames: Record<ProviderEffort, string> = { low: 'Low', medium: 'Medium', high: 'High' };

export function ProvidersScreen({ availableKinds }: { availableKinds: ProviderKind[] }) {
  const providers = useLoaded(api.providers);
  const [edited, setEdited] = useState<string>();
  const [error, setError] = useState<string>();

  const run = async (change: Promise<unknown>) => {
    try {
      await change;
      setEdited(undefined);
      setError(undefined);
      providers.reload();
    } catch (reason) {
      setError(messageOf(reason));
    }
  };

  const edit = (id: string | undefined) => {
    setEdited(id);
    setError(undefined);
  };

  return (
    <>
      {providers.error && <Notice tone="bad">{providers.error}</Notice>}
      <ul className="providers">
        {providers.data?.map((provider) => (
          <li key={provider.id}>
            {edited === provider.id ? (
              <ProviderForm
                provider={provider}
                availableKinds={availableKinds}
                error={error}
                onSave={(input) => void run(api.changeProvider(provider.id, input))}
                onCancel={() => edit(undefined)}
              />
            ) : (
              <ProviderRow
                provider={provider}
                onDefault={() => void run(api.setDefaultProvider(provider.id))}
                onEdit={() => edit(provider.id)}
                onRemove={() => void run(api.removeProvider(provider.id))}
              />
            )}
          </li>
        ))}
        {edited === '' && (
          <li>
            <ProviderForm availableKinds={availableKinds} error={error} onSave={(input) => void run(api.addProvider(input))} onCancel={() => edit(undefined)} />
          </li>
        )}
      </ul>
      {edited !== '' && providers.data && (
        <button type="button" className={providers.data.length === 0 ? 'primary' : undefined} onClick={() => edit('')}>
          Add a provider
        </button>
      )}
      {error && edited === undefined && <Notice tone="bad">{error}</Notice>}
    </>
  );
}

interface ProviderRowProps {
  provider: Provider;
  onDefault: () => void;
  onEdit: () => void;
  onRemove: () => void;
}

function ProviderRow({ provider, onDefault, onEdit, onRemove }: ProviderRowProps) {
  const [test, setTest] = useState<ProviderTest | 'running'>();
  const [isRemoving, setIsRemoving] = useState(false);

  const runTest = async () => {
    setTest('running');
    try {
      setTest(await api.testProvider(provider.id));
    } catch (reason) {
      setTest({ succeeded: false, error: messageOf(reason), durationMs: 0, usage: { inputTokens: 0, outputTokens: 0, searches: 0 } });
    }
  };

  return (
    <>
      <div className="provider">
        <label className="check">
          <input type="radio" name="default" checked={provider.isDefault} onChange={onDefault} />
          <strong>{provider.name}</strong>
          {provider.isDefault && <span className="quiet">Default</span>}
        </label>
        <span className="quiet">
          {[
            kinds[provider.kind].name,
            provider.model,
            `${effortNames[provider.effort]} effort`,
            provider.isFast && 'Fast',
            provider.address,
            kinds[provider.kind].needsKey && (provider.hasKey ? 'Key stored' : 'No key'),
          ]
            .filter(Boolean)
            .join(' · ')}
        </span>
        <div className="actions">
          <button type="button" onClick={() => void runTest()} disabled={test === 'running'}>
            Test
          </button>
          <button type="button" onClick={onEdit}>
            Change
          </button>
          {isRemoving ? (
            <button type="button" className="danger" onClick={onRemove}>
              Really remove
            </button>
          ) : (
            <button type="button" onClick={() => setIsRemoving(true)}>
              Remove
            </button>
          )}
        </div>
      </div>
      {provider.kind === 'codex' && <CodexSignIn />}
      {test && (
        <p className={`notice ${test === 'running' ? 'plain' : test.succeeded ? 'good' : 'bad'}`} role="status">
          {test === 'running'
            ? 'Testing…'
            : test.succeeded
              ? `Works · ${formatDuration(test.durationMs)} · ${test.usage.searches} ${test.usage.searches === 1 ? 'search' : 'searches'}`
              : test.error}
        </p>
      )}
    </>
  );
}

interface ProviderFormProps {
  provider?: Provider;
  availableKinds: ProviderKind[];
  error: string | undefined;
  onSave: (provider: ProviderInput) => void;
  onCancel: () => void;
}

function ProviderForm({ provider, availableKinds, error, onSave, onCancel }: ProviderFormProps) {
  const [kind, setKind] = useState<ProviderKind>(provider?.kind ?? 'openAi');
  const [name, setName] = useState(provider?.name ?? '');
  const [address, setAddress] = useState(provider?.address ?? '');
  const [model, setModel] = useState(provider?.model ?? '');
  const [effort, setEffort] = useState<ProviderEffort>(provider?.effort ?? 'low');
  const [chosenFast, setIsFast] = useState(provider?.isFast);
  const [key, setKey] = useState('');

  // Only a subscription is fast without a bill, so only there it is on from the start.
  const isFast = chosenFast ?? kind === 'codex';

  // The service drops a stored key when the address changes, so the form asks for it again.
  const keepsKey = provider !== undefined && provider.hasKey && provider.kind === kind && (provider.address ?? '') === address.trim().replace(/\/+$/, '');

  const save = (event: SubmitEvent) => {
    event.preventDefault();
    onSave({ name, kind, address, model, effort, isFast, key });
  };

  return (
    <form className="provider-form" onSubmit={save} autoComplete="off">
      <label>
        Kind
        <select value={kind} onChange={(event) => setKind(event.target.value as ProviderKind)}>
          {availableKinds.map((available) => (
            <option key={available} value={available}>
              {kinds[available].name}
            </option>
          ))}
        </select>
      </label>
      <label>
        Name
        <input value={name} onChange={(event) => setName(event.target.value)} maxLength={200} required autoFocus />
      </label>
      {kinds[kind].address && (
        <label>
          Address
          <input type="url" value={address} onChange={(event) => setAddress(event.target.value)} placeholder={kinds[kind].address} />
        </label>
      )}
      <label>
        Model
        <input value={model} onChange={(event) => setModel(event.target.value)} placeholder={kinds[kind].model} maxLength={200} required />
      </label>
      <label>
        Effort
        <select value={effort} onChange={(event) => setEffort(event.target.value as ProviderEffort)}>
          {Object.entries(effortNames).map(([value, label]) => (
            <option key={value} value={value}>
              {label}
            </option>
          ))}
        </select>
      </label>
      {kinds[kind].fast && (
        <label className="check">
          <input type="checkbox" checked={isFast} onChange={(event) => setIsFast(event.target.checked)} />
          {kinds[kind].fast}
        </label>
      )}
      {kinds[kind].needsKey && (
        <label>
          Key
          <input
            type="password"
            value={key}
            onChange={(event) => setKey(event.target.value)}
            placeholder={keepsKey ? 'Stored' : ''}
            autoComplete="new-password"
            required={!keepsKey}
          />
        </label>
      )}
      <div className="actions">
        <button type="submit" className="primary">
          Save
        </button>
        <button type="button" onClick={onCancel}>
          Cancel
        </button>
      </div>
      {error && <Notice tone="bad">{error}</Notice>}
    </form>
  );
}
