import { useState } from 'react';
import { api, type FormatInfo } from '../api';
import { Sprite } from '../components/Sprite';
import { Status } from '../components/Status';
import { UsageChart } from '../components/UsageChart';
import { pct, signedPts } from '../format';
import { href } from '../router';
import { useApi } from '../useApi';

export function UsagePage({ format, info }: { format: string; info?: FormatInfo }) {
  const [month, setMonth] = useState<string>();
  const [view, setView] = useState<'table' | 'chart'>('table');
  const state = useApi(() => api.top(format, month, 50), [format, month]);
  const go = (name: string) => { window.location.hash = href(format, 'pokemon', name); };

  return (
    <>
      <div className="filters">
        <label>Month{' '}
          <select value={month ?? ''} onChange={(e) => setMonth(e.target.value || undefined)}>
            <option value="">Latest</option>
            {info?.months.map((m) => <option key={m} value={m}>{m}</option>)}
          </select>
        </label>
        <div className="segmented" role="group" aria-label="View">
          <button aria-pressed={view === 'table'} onClick={() => setView('table')}>Table</button>
          <button aria-pressed={view === 'chart'} onClick={() => setView('chart')}>Chart</button>
        </div>
      </div>
      <Status state={state} empty={(d) => d.pokemon.length === 0}>
        {(d) => (
          <>
            <p className="muted small">
              Smogon usage stats for {d.month}, {d.cutoff}+ rating, from {d.battles.toLocaleString()} battles.
              {d.previousMonth && <> Change is in percentage points vs {d.previousMonth}.</>}
            </p>
            {view === 'chart' ? <UsageChart rows={d.pokemon.slice(0, 30)} onSelect={go} /> : (
              <div className="card table-card">
                <table>
                  <thead>
                    <tr><th className="num">#</th><th>Pokémon</th><th className="num">Usage</th><th className="num">Change</th><th className="num">Prev rank</th></tr>
                  </thead>
                  <tbody>
                    {d.pokemon.map((p) => (
                      <tr key={p.pokemon}>
                        <td className="num muted">{p.rank}</td>
                        <td><a className="mon-link" href={href(format, 'pokemon', p.pokemon)}><Sprite name={p.pokemon} size={32} />{p.pokemon}</a></td>
                        <td className="num">{pct(p.usage, 2)}</td>
                        <td className={`num ${p.usageChange && p.usageChange > 0.0005 ? 'up' : p.usageChange && p.usageChange < -0.0005 ? 'down' : 'muted'}`}>{signedPts(p.usageChange)}</td>
                        <td className="num muted">{p.previousRank ?? (d.previousMonth ? 'new' : '–')}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </>
        )}
      </Status>
    </>
  );
}
