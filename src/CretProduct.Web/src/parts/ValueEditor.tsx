import { useState, type SubmitEvent } from 'react';
import type { AttributeDefinition, Value } from '../api';
import { Notice } from './Notice';

interface ValueEditorProps {
  definition: AttributeDefinition;
  value: Value | null;
  error: string | undefined;
  onSave: (value: Value) => void;
  onRemove: (() => void) | undefined;
  onCancel: () => void;
}

export function ValueEditor({ definition, value, error, onSave, onRemove, onCancel }: ValueEditorProps) {
  const [text, setText] = useState(value === null ? '' : String(value));

  const save = (event: SubmitEvent) => {
    event.preventDefault();
    onSave(valueFrom(definition, text));
  };

  return (
    <form className="editor" onSubmit={save} onKeyDown={(event) => event.key === 'Escape' && onCancel()}>
      <Field definition={definition} text={text} onChange={setText} />
      {definition.unit && definition.form === 'number' && <span className="quiet">{definition.unit}</span>}
      <button type="submit" className="primary" disabled={text.trim() === ''}>
        Save
      </button>
      {onRemove && (
        <button type="button" onClick={onRemove}>
          Remove correction
        </button>
      )}
      <button type="button" onClick={onCancel}>
        Cancel
      </button>
      {error && <Notice tone="bad">{error}</Notice>}
    </form>
  );
}

function Field({ definition, text, onChange }: { definition: AttributeDefinition; text: string; onChange: (text: string) => void }) {
  if (definition.form === 'choice' || definition.form === 'yesNo') {
    const options = definition.form === 'choice' ? definition.options.map((option) => [option, option]) : [['true', 'Yes'], ['false', 'No']];
    return (
      <select aria-label={definition.label} value={text} onChange={(event) => onChange(event.target.value)} autoFocus>
        <option value="" disabled />
        {options.map(([key, name]) => (
          <option key={key} value={key}>
            {name}
          </option>
        ))}
      </select>
    );
  }

  return (
    <input
      aria-label={definition.label}
      type={definition.form === 'number' ? 'number' : 'text'}
      step="any"
      placeholder={definition.form === 'date' ? '2007-11-16' : undefined}
      value={text}
      onChange={(event) => onChange(event.target.value)}
      autoFocus
    />
  );
}

function valueFrom(definition: AttributeDefinition, text: string): Value {
  switch (definition.form) {
    case 'number':
      return Number(text);
    case 'yesNo':
      return text === 'true';
    default:
      return text;
  }
}
