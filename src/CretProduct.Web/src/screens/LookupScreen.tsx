import { useCallback, useEffect, useRef, useState, type SubmitEvent } from 'react';
import { api, type LookupDocument, type ProductType } from '../api';
import { formatMoment } from '../format';
import { navigate } from '../location';
import { Link } from '../parts/Link';
import { Notice } from '../parts/Notice';
import { Progress } from '../parts/Progress';
import { Result } from '../parts/Result';
import { StatusBadge } from '../parts/StatusBadge';
import { messageOf, useLoaded } from '../useLoaded';
import { useStored } from '../useStored';

const pollInterval = 1000;

interface LookupScreenProps {
  types: ProductType[];
  lookupId: string | undefined;
  productId: string | undefined;
  onLookup: () => void;
}

export function LookupScreen({ types, lookupId, productId, onLookup }: LookupScreenProps) {
  const providers = useLoaded(api.providers);
  const [query, setQuery] = useState('');
  const [storedType, setType] = useStored('type');
  const [providerId, setProviderId] = useState('');
  const [document, setDocument] = useState<LookupDocument>();
  const [error, setError] = useState<string>();
  const [isStarting, setIsStarting] = useState(false);

  const field = useRef<HTMLInputElement>(null);
  const type = types.some((candidate) => candidate.key === storedType) ? storedType : '';
  const isOpen = lookupId !== undefined || productId !== undefined;
  const isWorking = document?.status === 'queued' || document?.status === 'running';

  useEffect(() => {
    let isCurrent = true;
    const load = lookupId !== undefined ? api.lookup(lookupId) : productId !== undefined ? api.product(productId) : undefined;
    load?.then(
      (loaded) => isCurrent && setDocument(loaded),
      (reason: unknown) => isCurrent && setError(messageOf(reason)),
    );
    return () => {
      isCurrent = false;
      setDocument(undefined);
      setError(undefined);
    };
  }, [lookupId, productId]);

  useEffect(() => {
    if (!isWorking || document === undefined) {
      return undefined;
    }

    const timer = setTimeout(() => {
      api.lookup(document.id).then(setDocument, (reason: unknown) => setError(messageOf(reason)));
    }, pollInterval);
    return () => clearTimeout(timer);
  }, [document, isWorking]);

  const start = async (question: string, expectedType: string, refresh: boolean) => {
    setIsStarting(true);
    setError(undefined);
    try {
      const started = await api.startLookup(question, expectedType, providerId, refresh);
      onLookup();
      navigate(`/lookups/${started.id}`);
    } catch (reason) {
      setError(messageOf(reason));
    } finally {
      setIsStarting(false);
    }
  };

  const submit = (event: SubmitEvent) => {
    event.preventDefault();
    void start(query, type, false);

    // A barcode scanner types the next code over this one. On a phone the keyboard would hide the answer.
    if (window.matchMedia('(hover: hover)').matches) {
      field.current?.select();
    } else {
      field.current?.blur();
    }
  };

  return (
    <>
      <form className="ask" onSubmit={submit}>
        <input
          ref={field}
          type="search"
          aria-label="Barcode, type number or name"
          placeholder="Barcode, type number or name"
          value={query}
          onChange={(event) => setQuery(event.target.value)}
          maxLength={200}
          autoFocus={!isOpen}
          required
        />
        <select aria-label="Product type" value={type} onChange={(event) => setType(event.target.value)}>
          <option value="">Any type</option>
          {types.map((option) => (
            <option key={option.key} value={option.key}>
              {option.name}
            </option>
          ))}
        </select>
        {providers.data && providers.data.length > 1 && (
          <select aria-label="Provider" value={providerId} onChange={(event) => setProviderId(event.target.value)}>
            {providers.data.map((provider) => (
              <option key={provider.id} value={provider.isDefault ? '' : provider.id}>
                {provider.name}
              </option>
            ))}
          </select>
        )}
        <button type="submit" className="primary" disabled={isStarting || query.trim() === ''}>
          Look up
        </button>
      </form>
      {providers.data?.length === 0 && (
        <Notice tone="doubt">
          <Link to="/providers">Add a provider</Link> first.
        </Notice>
      )}
      {error && <Notice tone="bad">{error}</Notice>}
      {document && isWorking && !document.product && <Progress document={document} />}
      {document && (!isWorking || document.product) && (
        <Result
          document={document}
          types={types}
          onChange={setDocument}
          onRefresh={() => void start(document.query, document.product?.type ?? type, true)}
          onAsk={(version) => void start(version, document.product?.type ?? type, false)}
          isRefreshing={isStarting || isWorking}
        />
      )}
      {!isOpen && <KnownProducts types={types} type={type} />}
    </>
  );
}

function KnownProducts({ types, type }: { types: ProductType[]; type: string }) {
  const products = useLoaded(useCallback(() => api.products(), []));
  if (products.error) {
    return <Notice tone="bad">{products.error}</Notice>;
  }

  return (
    <ul className="known">
      {products.data?.filter((product) => type === '' || product.type === type).map((product) => (
        <li key={product.id}>
          <Link to={`/products/${product.id}`}>
            <span className="thumb">{product.imageUrl && <img src={product.imageUrl} alt="" loading="lazy" />}</span>
            <span className="name">
              {product.name}
              <small>{[types.find(({ key }) => key === product.type)?.name, product.mpn].filter(Boolean).join(' · ')}</small>
            </span>
            <StatusBadge status={product.status} />
            <time dateTime={product.updatedAt}>{formatMoment(product.updatedAt)}</time>
          </Link>
        </li>
      ))}
    </ul>
  );
}
