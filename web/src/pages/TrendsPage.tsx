import { useState } from 'react';
import { api, type TrendEntry, type TrendReport } from '../api';
import { Sparkline } from '../components/Sparkline';
import { Sprite } from '../components/Sprite';
import { Status } from '../components/Status';
import { pct, signedPts } from '../format';
import { href } from '../router';
import { useApi } from '../useApi';

function TrendTable({ format, title, rows }: { format: string; title: string; rows: TrendEntry[] }) {
  return (
    <section className="card table-card">
      <h3>{title}</h3>
      {rows.length === 0 ? <p className="muted small">Nothing here yet.</p> : (
        <table>
          <thead><tr><th>Pokémon</th><th className="num">From</th><th className="num">To</th><th className="num">Change</th><th>Trend</th></tr></thead>
          <tbody>
            {rows.map((r) => (
              <tr key={r.pokemon}>
                <td><a className="mon-link" href={href(format, 'pokemon', r.pokemon)}><Sprite name={r.pokemon} size={32} />{r.pokemon}</a></td>
                <td className="num muted">{pct(r.from)}</td>
                <td className="num">{pct(r.to)}</td>
                <td className={`num ${r.change > 0 ? 'up' : 'down'}`}>{signedPts(r.change)}</td>
                <td className="spark-cell"><Sparkline series={r.series} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </section>
  );
}

function Report({ format, report }: { format: string; report: TrendReport }) {
  return (
    <div className="two-col">
      <TrendTable format={format} title="Rising" rows={report.risers} />
      <TrendTable format={format} title="Falling" rows={report.fallers} />
    </div>
  );
}

export function TrendsPage({ format }: { format: string }) {
  const [source, setSource] = useState<'weekly' | 'monthly'>('weekly');
  const [months, setMonths] = useState(3);
  const [weeks, setWeeks] = useState(4);
  const monthly = useApi(() => (source === 'monthly' ? api.monthlyTrends(format, months) : Promise.resolve(undefined)), [format, months, source]);
  const weekly = useApi(() => (source === 'weekly' ? api.weeklyTrends(format, weeks) : Promise.resolve(undefined)), [format, weeks, source]);

  return (
    <>
      <div className="filters">
        <div className="segmented" role="group" aria-label="Source">
          <button aria-pressed={source === 'weekly'} onClick={() => setSource('weekly')}>This week (replays)</button>
          <button aria-pressed={source === 'monthly'} onClick={() => setSource('monthly')}>Monthly (Smogon)</button>
        </div>
        {source === 'monthly' ? (
          <label>Compare{' '}
            <select value={months} onChange={(e) => setMonths(Number(e.target.value))}>
              {[2, 3, 6, 12].map((m) => <option key={m} value={m}>Last {m} months</option>)}
            </select>
          </label>
        ) : (
          <label>Compare{' '}
            <select value={weeks} onChange={(e) => setWeeks(Number(e.target.value))}>
              {[2, 4, 8].map((w) => <option key={w} value={w}>Last {w} weeks</option>)}
            </select>
          </label>
        )}
      </div>
      {source === 'monthly' ? (
        <Status state={monthly}>
          {(d) => d && (
            <>
              <p className="muted small">Usage change from {d.report.fromPeriod} to {d.report.toPeriod} ({d.cutoff}+), in percentage points.</p>
              <Report format={format} report={d.report} />
            </>
          )}
        </Status>
      ) : (
        <Status state={weekly}>
          {(d) => d && (
            <>
              <p className="muted small">
                Share of teams from {d.report.fromPeriod} to {d.report.toPeriod}, from {d.games.toLocaleString()} replay teams
                ({d.weeks.map((w) => `${w.week}: ${w.games}`).join(', ')}).
              </p>
              <Report format={format} report={d.report} />
            </>
          )}
        </Status>
      )}
    </>
  );
}
