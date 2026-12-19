import { useEffect, useState } from 'react';

/** Hash routes: #/{format}/{page}/{param?} — e.g. #/gen9ou/pokemon/great-tusk */
export interface Route { format?: string; page: string; param?: string }

export function parseHash(hash: string): Route {
  const [format, page, ...rest] = hash.replace(/^#\/?/, '').split('/').filter(Boolean).map(decodeURIComponent);
  return { format, page: page ?? 'usage', param: rest.join('/') || undefined };
}

export const href = (format: string, page: string, param?: string) =>
  `#/${format}/${page}${param ? `/${encodeURIComponent(param)}` : ''}`;

export function useRoute(): Route {
  const [route, setRoute] = useState(() => parseHash(window.location.hash));
  useEffect(() => {
    const onChange = () => { setRoute(parseHash(window.location.hash)); window.scrollTo(0, 0); };
    window.addEventListener('hashchange', onChange);
    return () => window.removeEventListener('hashchange', onChange);
  }, []);
  return route;
}
