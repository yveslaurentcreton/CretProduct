import { useEffect } from 'react';
import { api, type About, type ProductType } from './api';
import { useAddress } from './location';
import { Link } from './parts/Link';
import { Mark } from './parts/Mark';
import { Notice } from './parts/Notice';
import { CompareScreen } from './screens/CompareScreen';
import { LookupScreen } from './screens/LookupScreen';
import { ProductTypesScreen } from './screens/ProductTypesScreen';
import { ProvidersScreen } from './screens/ProvidersScreen';
import { useLoaded } from './useLoaded';

const sections = [
  { path: '/', name: 'Look up' },
  { path: '/compare', name: 'Compare' },
  { path: '/providers', name: 'Providers' },
  { path: '/product-types', name: 'Product types' },
];

export function App() {
  const address = useAddress();
  const about = useLoaded(api.about);
  const types = useLoaded(api.productTypes);
  const name = about.data?.name;

  useEffect(() => {
    if (name !== undefined) {
      document.title = name;
    }
  }, [name]);

  const [section = '', id] = address.pathname.split('/').filter(Boolean);
  const current = sections.find(({ path }) => path === `/${section}`)?.path ?? '/';
  const error = about.error ?? types.error;
  return (
    <>
      <header className="top">
        <strong className="brand">
          <Mark />
          {name}
        </strong>
        <nav>
          {sections.map(({ path, name: label }) => (
            <Link key={path} to={path} aria-current={path === current ? 'page' : undefined}>
              {label}
            </Link>
          ))}
        </nav>
        {about.data && (
          <span className="allowance" title="Lookups in the last 24 hours">
            {about.data.lookupsToday} / {about.data.maximumPerDay}
          </span>
        )}
      </header>
      <main>
        {error && <Notice tone="bad">{error}</Notice>}
        {about.data && types.data && (
          <Screen section={section} id={id} about={about.data} types={types.data} address={address} onLookup={about.reload} />
        )}
      </main>
    </>
  );
}

interface ScreenProps {
  section: string;
  id: string | undefined;
  about: About;
  types: ProductType[];
  address: URL;
  onLookup: () => void;
}

function Screen({ section, id, about, types, address, onLookup }: ScreenProps) {
  switch (section) {
    case 'compare':
      return <CompareScreen types={types} productIds={address.searchParams.getAll('product')} />;
    case 'providers':
      return <ProvidersScreen availableKinds={about.providerKinds} />;
    case 'product-types':
      return <ProductTypesScreen types={types} selected={id} />;
    default:
      return (
        <LookupScreen
          types={types}
          lookupId={section === 'lookups' ? id : undefined}
          productId={section === 'products' ? id : undefined}
          onLookup={onLookup}
        />
      );
  }
}
