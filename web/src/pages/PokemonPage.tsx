import { useState } from 'react';
import { api } from '../api';
import { ShareList } from '../components/ShareList';
import { Sprite } from '../components/Sprite';
import { Status } from '../components/Status';
import { pct } from '../format';
import { href } from '../router';
import { useApi } from '../useApi';

export function PokemonPage({ format, name }: { format: string; name: string }) {
  const state = useApi(() => api.pokemon(format, name), [format, name]);
  const [copied, setCopied] = useState(false);
  const go = (n: string) => { window.location.hash = href(format, 'pokemon', n); };

  return (
    <Status state={state}>
      {(p) => (
        <>
          <header className="mon-header">
            <Sprite name={p.pokemon} size={96} />
            <div>
              <h2>{p.pokemon}</h2>
              <p className="muted">#{p.rank} in {p.format} · {pct(p.usage, 2)} usage in {p.month} ({p.cutoff}+)</p>
              <p className="muted small">
                Last {p.replays.days} days of replays: {p.replays.games} teams
                {p.replays.winRate !== null && p.replays.games > 0 && <> · {pct(p.replays.winRate)} win rate</>}
              </p>
            </div>
          </header>
          <div className="card-grid">
            <ShareList title="Moves" rows={p.moves} max={10} />
            <ShareList title="Items" rows={p.items} />
            <ShareList title="Abilities" rows={p.abilities} />
            <ShareList title="Tera types" rows={p.teraTypes} />
            <ShareList title="EV spreads" rows={p.spreads.map((s) => ({ name: s.spread, share: s.share }))} max={6} />
            <ShareList title="Teammates" rows={p.teammates} max={10} onSelect={go} />
            <section className="card">
              <h3>Checks and counters</h3>
              {p.counters.length === 0 ? <p className="muted small">Not enough data</p> : (
                <ul className="share-list">
                  {p.counters.slice(0, 10).map((c) => (
                    <li key={c.name} title={`Score ${c.score.toFixed(3)} over ${Math.round(c.matchups)} matchups`}>
                      <button className="link" onClick={() => go(c.name)}>{c.name}</button>
                      <span className="meter" aria-hidden><span style={{ width: `${Math.max(0, c.score) * 100}%` }} /></span>
                      <span className="num">{pct(c.score)}</span>
                    </li>
                  ))}
                </ul>
              )}
              <p className="muted small">How often it KOs or forces out {p.pokemon}, minus 4 standard deviations.</p>
            </section>
            <section className="card">
              <h3>Most common choices</h3>
              <p className="muted small">The top item, ability, spread and moves, each picked separately. They may not come from one real set, so check it before you use it.</p>
              <pre className="paste">{p.export}</pre>
              <button onClick={async () => { await navigator.clipboard.writeText(p.export); setCopied(true); }}>
                {copied ? 'Copied' : 'Copy for Showdown'}
              </button>
            </section>
          </div>
        </>
      )}
    </Status>
  );
}
