import { Fragment, useCallback, useEffect, useState, type CSSProperties } from 'react';
import { api, type Attribute, type AttributeDefinition, type LookupDocument, type ProductType } from '../api';
import { certaintyNames, differ, formatValue } from '../format';
import { navigate } from '../location';
import { Link } from '../parts/Link';
import { Notice } from '../parts/Notice';
import { StatusBadge } from '../parts/StatusBadge';
import { messageOf, useLoaded } from '../useLoaded';

const maximumProducts = 4;

export function CompareScreen({ types, productIds }: { types: ProductType[]; productIds: string[] }) {
  const known = useLoaded(useCallback(() => api.products(), []));
  const [documents, setDocuments] = useState<LookupDocument[]>([]);
  const [error, setError] = useState<string>();
  const [showsDifferences, setShowsDifferences] = useState(false);
  const selection = [...new Set(productIds)].slice(0, maximumProducts).join(' ');

  useEffect(() => {
    let isCurrent = true;
    Promise.all(selection.split(' ').filter(Boolean).map(api.product)).then(
      (loaded) => {
        if (isCurrent) {
          setDocuments(loaded);
          setError(undefined);
        }
      },
      (reason: unknown) => isCurrent && setError(messageOf(reason)),
    );
    return () => {
      isCurrent = false;
    };
  }, [selection]);

  const ids = selection.split(' ').filter(Boolean);
  const show = (next: string[]) => navigate(`/compare${next.length > 0 ? '?' : ''}${next.map((id) => `product=${id}`).join('&')}`);
  const choices = known.data?.filter((product) => !ids.includes(product.id)) ?? [];
  const rows = definitionsOf(documents, types).map((definition) => {
    const attributes = documents.map((document) => document.attributes.find((attribute) => attribute.key === definition.key));
    return { definition, attributes, differs: differ(attributes) };
  });
  const visibleRows = showsDifferences ? rows.filter((row) => row.differs) : rows;

  return (
    <>
      <div className="toolbar">
        <select
          aria-label="Add a product"
          value=""
          onChange={(event) => show([...ids, event.target.value])}
          disabled={ids.length >= maximumProducts || choices.length === 0}
        >
          <option value="">Add a product…</option>
          {choices.map((product) => (
            <option key={product.id} value={product.id}>
              {[product.name, product.mpn].filter(Boolean).join(' · ')}
            </option>
          ))}
        </select>
        <label className="check">
          <input type="checkbox" checked={showsDifferences} onChange={(event) => setShowsDifferences(event.target.checked)} />
          Only differences
        </label>
      </div>
      {(error ?? known.error) && <Notice tone="bad">{error ?? known.error}</Notice>}
      {documents.length > 0 && (
        <div className="scroll">
          <table className="compare" style={{ '--products': documents.length } as CSSProperties}>
            <thead>
              <tr>
                <td />
                {documents.map((document) => (
                  <th key={document.id} scope="col">
                    {document.images[0] && <img src={document.images[0].url} alt="" />}
                    <Link to={`/products/${document.product?.id}`}>{document.product?.name}</Link>
                    <small className="code">{document.product?.mpn}</small>
                    <span className="column-foot">
                      <StatusBadge status={document.status} />
                      <button type="button" className="icon" aria-label={`Remove ${document.product?.name}`} onClick={() => show(ids.filter((id) => id !== document.product?.id))}>
                        <svg viewBox="0 0 16 16" aria-hidden="true">
                          <path d="m4 4 8 8M12 4l-8 8" />
                        </svg>
                      </button>
                    </span>
                  </th>
                ))}
              </tr>
            </thead>
            <tbody>
              {visibleRows.map(({ definition, attributes, differs }, index) => (
                <Fragment key={definition.key}>
                  {definition.group !== visibleRows[index - 1]?.definition.group && (
                    <tr className="group">
                      <th colSpan={documents.length + 1} scope="colgroup">
                        <span>{definition.group}</span>
                      </th>
                    </tr>
                  )}
                  <tr className={differs ? 'differs' : undefined}>
                    <th scope="row">{definition.label}</th>
                    {documents.map((document, column) => (
                      <Cell key={document.id} definition={definition} attribute={attributes[column]} />
                    ))}
                  </tr>
                </Fragment>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  );
}

function Cell({ definition, attribute }: { definition: AttributeDefinition; attribute: Attribute | undefined }) {
  const isDoubtful = attribute?.certainty === 'single' || attribute?.certainty === 'disputed';
  return (
    <td className={attribute?.value == null ? 'unknown' : undefined}>
      {formatValue(attribute?.value ?? null, definition)}
      {isDoubtful && attribute.certainty && <small className={`certainty ${attribute.certainty}`}>{certaintyNames[attribute.certainty]}</small>}
    </td>
  );
}

// The lines of every type in the comparison. The same key is the same line.
function definitionsOf(documents: LookupDocument[], types: ProductType[]): AttributeDefinition[] {
  const definitions = new Map<string, AttributeDefinition>();
  for (const document of documents) {
    for (const definition of types.find((type) => type.key === document.product?.type)?.attributes ?? []) {
      if (!definitions.has(definition.key)) {
        definitions.set(definition.key, definition);
      }
    }
  }

  const all = [...definitions.values()];
  const groups = [...new Set(all.map((definition) => definition.group))];
  return groups.flatMap((group) => all.filter((definition) => definition.group === group));
}
