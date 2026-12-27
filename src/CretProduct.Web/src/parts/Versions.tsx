import type { LookupDocument } from '../api';
import { navigate } from '../location';

interface VersionsProps {
  document: LookupDocument;
  onAsk: (query: string) => void;
  isAsking: boolean;
}

// The question fits several versions. The product that is shown is the best guess among them.
export function Versions({ document, onAsk, isAsking }: VersionsProps) {
  return (
    <section className="versions" aria-label="Versions">
      <h2>Which one is it?</h2>
      <ul>
        {document.versions.map((version) => {
          const isShown = version.productId !== null && version.productId === document.product?.id;
          const open = () => (version.productId === null ? onAsk(version.query) : navigate(`/products/${version.productId}`));
          return (
            <li key={`${version.name} ${version.query}`}>
              <button type="button" aria-pressed={isShown} disabled={isAsking || isShown} onClick={open}>
                {version.name}
                <small className="code">{version.mpn ?? version.ean}</small>
              </button>
            </li>
          );
        })}
      </ul>
    </section>
  );
}
