import { useState, type SubmitEvent } from 'react';
import { api, type LookupDocument, type Picture } from '../api';
import { siteOf } from '../format';
import { messageOf } from '../useLoaded';
import { Notice } from './Notice';

interface PicturesProps {
  document: LookupDocument;
  productId: string;
  name: string;
  onChange: (document: LookupDocument) => void;
}

// The picture of the product, with the others to choose from.
export function Pictures({ document, productId, name, onChange }: PicturesProps) {
  const [isAdding, setIsAdding] = useState(false);
  const [address, setAddress] = useState('');
  const [error, setError] = useState<string>();
  const [isSaving, setIsSaving] = useState(false);
  const [picture, ...others] = document.images;

  const save = async (change: Promise<LookupDocument>) => {
    setIsSaving(true);
    setError(undefined);
    try {
      onChange(await change);
      setIsAdding(false);
      setAddress('');
    } catch (reason) {
      setError(messageOf(reason));
    } finally {
      setIsSaving(false);
    }
  };

  const add = (event: SubmitEvent) => {
    event.preventDefault();
    void save(api.chooseImage(productId, address));
  };

  if (document.progress?.step === 'cover') {
    return <div className="pictures"><p className="picture waiting" role="status">Choosing the cover…</p></div>;
  }

  return (
    <div className="pictures">
      {picture && (
        <>
          <a className="picture" href={picture.url} target="_blank" rel="noreferrer">
            <img src={picture.url} alt={name} />
          </a>
          <Caption document={document} picture={picture} onUndo={() => void save(api.removeChosenImage(productId))} />
        </>
      )}
      {others.length > 0 && (
        <div className="choices">
          {others.map((other) => (
            <button
              key={other.url}
              type="button"
              title={other.seen ?? undefined}
              aria-label={['Use this picture', other.seen].filter(Boolean).join(': ')}
              onClick={() => void save(api.chooseImage(productId, other.url))}
              disabled={isSaving}
            >
              <img src={other.url} alt="" loading="lazy" />
            </button>
          ))}
        </div>
      )}
      {!isAdding && (
        <button type="button" className="link" onClick={() => setIsAdding(true)}>
          {picture ? 'Another picture' : 'Add a picture'}
        </button>
      )}
      {isAdding && (
        <form onSubmit={add} onKeyDown={(event) => event.key === 'Escape' && setIsAdding(false)}>
          <input
            type="url"
            aria-label="Address of a picture or page"
            placeholder="Address of a picture or page"
            value={address}
            onChange={(event) => setAddress(event.target.value)}
            required
            autoFocus
          />
          <button type="submit" className="primary" disabled={isSaving}>
            Use
          </button>
          <button type="button" onClick={() => setIsAdding(false)}>
            Cancel
          </button>
        </form>
      )}
      {error && <Notice tone="bad">{error}</Notice>}
    </div>
  );
}

function Caption({ document, picture, onUndo }: { document: LookupDocument; picture: Picture; onUndo: () => void }) {
  const source = document.sources.find(({ id }) => id === picture.source);
  return (
    <p className="quiet">
      {picture.version === 'different' && <strong className="other-version">Another version</strong>}
      {picture.seen}
      {source && (
        <a href={source.url} target="_blank" rel="noreferrer">
          {siteOf(source.url)}
        </a>
      )}
      {picture.chosen && (
        <button type="button" className="link" onClick={onUndo}>
          Undo choice
        </button>
      )}
    </p>
  );
}
