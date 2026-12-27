import { useState } from 'react';
import type { LookupDocument, ProductType } from '../api';
import { codeNames, doubtNames, formatCount, formatDuration, formatMoment, kindNames, siteOf } from '../format';
import { AttributeTable } from './AttributeTable';
import { Link } from './Link';
import { Notice } from './Notice';
import { Pictures } from './Pictures';
import { StatusBadge } from './StatusBadge';
import { Versions } from './Versions';

interface ResultProps {
  document: LookupDocument;
  types: ProductType[];
  onChange: (document: LookupDocument) => void;
  onRefresh: () => void;
  onAsk: (query: string) => void;
  isRefreshing: boolean;
}

export function Result({ document, types, onChange, onRefresh, onAsk, isRefreshing }: ResultProps) {
  const [showsJson, setShowsJson] = useState(false);
  const { product } = document;
  const type = types.find((candidate) => candidate.key === product?.type);
  return (
    <article className="result">
      {product && <Pictures document={document} productId={product.id} name={product.name} onChange={onChange} />}
      <div className="details">
        <header>
          <div className="identity">
            <StatusBadge status={document.status} />
            <h1>{product?.name ?? document.query}</h1>
            {product && (
              <dl>
                <Fact name="Type" value={type?.name} />
                {type?.labels.brand && <Fact name={type.labels.brand} value={product.brand} />}
                <Fact name={type?.labels.model ?? 'Model'} value={product.model} />
                <Fact name={type?.labels.partNumber ?? 'Type number'} value={product.mpn} isCode />
                <Fact name="EAN" value={product.eans.join(', ')} isCode />
              </dl>
            )}
            {document.doubts.length > 0 && <Notice tone="doubt">{document.doubts.map((doubt) => doubtNames[doubt]).join(' · ')}</Notice>}
            {document.error && <Notice tone="bad">{document.error}</Notice>}
          </div>
          <div className="actions">
            <button type="button" onClick={onRefresh} disabled={isRefreshing}>
              Look up again
            </button>
            {product && (
              <Link className="button" to={`/compare?product=${product.id}`}>
                Compare
              </Link>
            )}
            <button type="button" aria-pressed={showsJson} onClick={() => setShowsJson(!showsJson)}>
              JSON
            </button>
          </div>
        </header>
        {document.versions.length > 0 && <Versions document={document} onAsk={onAsk} isAsking={isRefreshing} />}
        {showsJson && <pre>{JSON.stringify(document, null, 2)}</pre>}
        {product && type && !showsJson && (
          <>
            <AttributeTable document={document} productId={product.id} type={type} onChange={onChange} />
            <Sources document={document} />
          </>
        )}
        {document.run && (
          <footer className="quiet">
            {document.run.provider} · {document.run.model} · {formatDuration(document.run.durationMs)} · {document.run.usage.searches} searches ·{' '}
            {formatCount(document.run.usage.inputTokens)} tokens in, {formatCount(document.run.usage.outputTokens)} out · {formatMoment(document.run.finishedAt)}
            {document.fromStorage && ' · from storage'}
          </footer>
        )}
      </div>
    </article>
  );
}

function Fact({ name, value, isCode }: { name: string; value: string | null | undefined; isCode?: boolean }) {
  return value ? (
    <div>
      <dt>{name}</dt>
      <dd className={isCode ? 'code' : undefined}>{value}</dd>
    </div>
  ) : null;
}

function Sources({ document }: { document: LookupDocument }) {
  return (
    <section className="sources">
      <h2>Sources</h2>
      <ol>
        {document.sources.map((source) => (
          <li key={source.id} value={source.id}>
            <a href={source.url} target="_blank" rel="noreferrer">
              {source.title}
            </a>
            <span className="quiet">{[siteOf(source.url), kindNames[source.kind], codeNames[source.code]].filter(Boolean).join(' · ')}</span>
          </li>
        ))}
      </ol>
    </section>
  );
}
