import { useState } from 'react';
import { api } from '../api';
import { Sprite } from '../components/Sprite';
import { Status } from '../components/Status';
import { pct } from '../format';
import { href } from '../router';
import { useApi } from '../useApi';
import { DaysSelect } from './TeamsPage';

export function CoresPage({ format }: { format: string }) {
  const [size, setSize] = useState(2);
  const [days, setDays] = useState(7);
  const [minGames, setMinGames] = useState(10);
  const state = useApi(() => api.cores(format, size, days, minGames), [format, size, days, minGames]);

  return (
    <>
      <div className="filters">
        <div className="segmented" role="group" aria-label="Core size">
          <button aria-pressed={size === 2} onClick={() => setSize(2)}>Pairs</button>
          <button aria-pressed={size === 3} onClick={() => setSize(3)}>Trios</button>
        </div>
        <DaysSelect days={days} setDays={setDays} />
        <label>Min games{' '}
          <select value={minGames} onChange={(e) => setMinGames(Number(e.target.value))}>
            {[1, 5, 10, 25, 50].map((n) => <option key={n} value={n}>{n}</option>)}
          </select>
        </label>
      </div>
      <Status state={state} empty={(d) => d.cores.length === 0}>
        {(d) => (
          <div className="card table-card">
            <table>
              <thead><tr><th>Core</th><th className="num">Teams</th><th className="num">Share of teams</th><th className="num">Win rate</th><th className="num">W–L</th></tr></thead>
              <tbody>
                {d.cores.map((c) => (
                  <tr key={c.key}>
                    <td>
                      <span className="core">
                        {c.pokemon.map((p) => (
                          <a key={p} className="mon-link" href={href(format, 'pokemon', p)}><Sprite name={p} size={32} />{p}</a>
                        ))}
                      </span>
                    </td>
                    <td className="num">{c.games}</td>
                    <td className="num">{pct(c.usage)}</td>
                    <td className="num">{pct(c.winRate)}</td>
                    <td className="num muted">{c.wins}–{c.losses}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Status>
    </>
  );
}
