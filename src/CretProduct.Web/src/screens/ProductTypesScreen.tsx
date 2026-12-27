import { Fragment } from 'react';
import type { ProductType } from '../api';
import { formNames } from '../format';
import { Link } from '../parts/Link';

export function ProductTypesScreen({ types, selected }: { types: ProductType[]; selected: string | undefined }) {
  const type = types.find((candidate) => candidate.key === selected) ?? types[0];
  return (
    <>
      <nav className="tabs" aria-label="Product types">
        {types.map((candidate) => (
          <Link key={candidate.key} to={`/product-types/${candidate.key}`} aria-current={candidate === type ? 'page' : undefined}>
            {candidate.name} <small>{candidate.attributes.length}</small>
          </Link>
        ))}
      </nav>
      <div className="scroll">
        <table className="definitions">
          <thead>
            <tr>
              <th scope="col">Attribute</th>
              <th scope="col">Key</th>
              <th scope="col">Form</th>
              <th scope="col">Unit or choices</th>
            </tr>
          </thead>
          <tbody>
            {type?.attributes.map((attribute, index) => (
              <Fragment key={attribute.key}>
                {attribute.group !== type.attributes[index - 1]?.group && (
                  <tr className="group">
                    <th colSpan={4} scope="colgroup">
                      {attribute.group}
                    </th>
                  </tr>
                )}
                <tr>
                  <th scope="row">{attribute.label}</th>
                  <td className="code">{attribute.key}</td>
                  <td>{formNames[attribute.form]}</td>
                  <td>{attribute.options.length > 0 ? attribute.options.join(', ') : attribute.unit}</td>
                </tr>
              </Fragment>
            ))}
          </tbody>
        </table>
      </div>
    </>
  );
}
