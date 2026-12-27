import { Fragment, useState } from 'react';
import { api, type Attribute, type AttributeDefinition, type LookupDocument, type ProductType, type Source, type Value } from '../api';
import { certaintyNames, formatValue } from '../format';
import { messageOf } from '../useLoaded';
import { ValueEditor } from './ValueEditor';

interface AttributeTableProps {
  document: LookupDocument;
  productId: string;
  type: ProductType;
  onChange: (document: LookupDocument) => void;
}

export function AttributeTable({ document, productId, type, onChange }: AttributeTableProps) {
  const [editedKey, setEditedKey] = useState<string>();
  const [error, setError] = useState<string>();
  const attributes = new Map(document.attributes.map((attribute) => [attribute.key, attribute]));

  const save = async (change: Promise<LookupDocument>) => {
    try {
      onChange(await change);
      setEditedKey(undefined);
      setError(undefined);
    } catch (reason) {
      setError(messageOf(reason));
    }
  };

  const edit = (key: string | undefined) => {
    setEditedKey(key);
    setError(undefined);
  };

  return (
    <table className="attributes">
      <tbody>
        {type.attributes.map((definition, index) => {
          const attribute = attributes.get(definition.key);
          return (
            <Fragment key={definition.key}>
              {definition.group !== type.attributes[index - 1]?.group && (
                <tr className="group">
                  <th colSpan={4} scope="colgroup">
                    {definition.group}
                  </th>
                </tr>
              )}
              {attribute && editedKey === definition.key ? (
                <tr className="editing">
                  <th scope="row">{definition.label}</th>
                  <td colSpan={3}>
                    <ValueEditor
                      definition={definition}
                      value={attribute.value}
                      error={error}
                      onSave={(value: Value) => void save(api.correct(productId, definition.key, value))}
                      onRemove={
                        attribute.certainty === 'corrected' ? () => void save(api.removeCorrection(productId, definition.key)) : undefined
                      }
                      onCancel={() => edit(undefined)}
                    />
                  </td>
                </tr>
              ) : (
                attribute && (
                  <AttributeRow
                    definition={definition}
                    attribute={attribute}
                    sources={document.sources}
                    onEdit={() => edit(definition.key)}
                    onChoose={(value) => void save(api.correct(productId, definition.key, value))}
                    onUndo={() => void save(api.removeCorrection(productId, definition.key))}
                  />
                )
              )}
            </Fragment>
          );
        })}
      </tbody>
    </table>
  );
}

interface AttributeRowProps {
  definition: AttributeDefinition;
  attribute: Attribute;
  sources: Source[];
  onEdit: () => void;
  onChoose: (value: Value) => void;
  onUndo: () => void;
}

function AttributeRow({ definition, attribute, sources, onEdit, onChoose, onUndo }: AttributeRowProps) {
  const { value, certainty } = attribute;
  return (
    <tr className={value === null ? 'unknown' : undefined}>
      <th scope="row">{definition.label}</th>
      <td className="value">
        {formatValue(value, definition)}
        {value !== null && certainty === 'disputed' && (
          <button type="button" className="link" onClick={() => onChoose(value)} aria-label={`Keep ${formatValue(value, definition)} for ${definition.label}`}>
            Keep
          </button>
        )}
        {attribute.deviations.map((deviation) => (
          <span key={String(deviation.value)} className="deviation">
            <button type="button" className="link" onClick={() => onChoose(deviation.value)} title="Use this value">
              {formatValue(deviation.value, definition)}
            </button>{' '}
            <SourceLinks ids={deviation.sources} sources={sources} />
          </span>
        ))}
      </td>
      <td className={`certainty ${certainty ?? ''}`}>
        {certainty && certaintyNames[certainty]} <SourceLinks ids={attribute.sources} sources={sources} />
        {certainty === 'corrected' && (
          <button type="button" className="link" onClick={onUndo} aria-label={`Undo ${definition.label}`}>
            Undo
          </button>
        )}
      </td>
      <td className="edit">
        <button type="button" className="icon" onClick={onEdit} aria-label={`Correct ${definition.label}`}>
          <svg viewBox="0 0 16 16" aria-hidden="true">
            <path d="m10.5 3 2.5 2.5L6 12.5l-3 .5.5-3z" />
          </svg>
        </button>
      </td>
    </tr>
  );
}

function SourceLinks({ ids, sources }: { ids: number[]; sources: Source[] }) {
  return (
    <span className="source-links">
      {ids.map((id) => {
        const source = sources.find((candidate) => candidate.id === id);
        return (
          source && (
            <a key={id} href={source.url} target="_blank" rel="noreferrer" title={source.title} aria-label={`Source ${id}: ${source.title}`}>
              {id}
            </a>
          )
        );
      })}
    </span>
  );
}
