import { useEffect } from 'react';
import { api } from './api';
import { formatLabel } from './format';
import { CoresPage } from './pages/CoresPage';
import { PokemonPage } from './pages/PokemonPage';
import { TeamsPage } from './pages/TeamsPage';
import { TrendsPage } from './pages/TrendsPage';
import { UsagePage } from './pages/UsagePage';
import { href, useRoute } from './router';
import { useApi } from './useApi';

const PAGES = [
  { id: 'usage', label: 'Usage' },
  { id: 'teams', label: 'Teams' },
  { id: 'cores', label: 'Cores' },
  { id: 'trends', label: 'Trends' },
];

export default function App() {
  const route = useRoute();
  const formats = useApi(() => api.formats(), []);
  const format = route.format ?? formats.data?.[0]?.format ?? 'gen9ou';
  const info = formats.data?.find((f) => f.format === format);

  useEffect(() => {
    if (!route.format && formats.data) window.location.replace(href(format, 'usage'));
  }, [route.format, formats.data, format]);

  return (
    <div className="app">
      <header className="topbar">
        <a className="brand" href={href(format, 'usage')}>Showdown Meta Tracker</a>
        <nav>
          {PAGES.map((p) => (
            <a key={p.id} href={href(format, p.id)} aria-current={route.page === p.id ? 'page' : undefined}>{p.label}</a>
          ))}
        </nav>
        <label className="format-select">
          <span className="visually-hidden">Format</span>
          <select value={format} onChange={(e) => { window.location.hash = href(e.target.value, route.page === 'pokemon' ? 'usage' : route.page); }}>
            {(formats.data?.length ? formats.data.map((f) => f.format) : [format]).map((f) => (
              <option key={f} value={f}>{formatLabel(f)}</option>
            ))}
          </select>
        </label>
      </header>
      <main>
        {formats.error && <div className="notice">Can't reach the API: {formats.error.message}</div>}
        {route.page === 'usage' && <UsagePage format={format} info={info} />}
        {route.page === 'pokemon' && route.param && <PokemonPage format={format} name={route.param} />}
        {route.page === 'teams' && <TeamsPage format={format} />}
        {route.page === 'cores' && <CoresPage format={format} />}
        {route.page === 'trends' && <TrendsPage format={format} />}
      </main>
      <footer className="muted small">
        Data from <a href="https://www.smogon.com/stats/">Smogon usage stats</a> and the public{' '}
        <a href="https://replay.pokemonshowdown.com/">Pokémon Showdown replay archive</a>. Unofficial and not affiliated with Smogon or Pokémon Showdown.
      </footer>
    </div>
  );
}
