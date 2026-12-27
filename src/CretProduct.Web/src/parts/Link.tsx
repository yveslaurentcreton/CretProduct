import type { AnchorHTMLAttributes, MouseEvent } from 'react';
import { navigate } from '../location';

interface LinkProps extends AnchorHTMLAttributes<HTMLAnchorElement> {
  to: string;
}

// A plain click stays in the page; a click with a modifier key does what the browser does with a link.
export function Link({ to, ...anchor }: LinkProps) {
  const open = (event: MouseEvent) => {
    if (event.button === 0 && !event.metaKey && !event.ctrlKey && !event.shiftKey && !event.altKey) {
      event.preventDefault();
      navigate(to);
    }
  };
  return <a href={to} onClick={open} {...anchor} />;
}
