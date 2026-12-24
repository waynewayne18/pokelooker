import { useState } from 'react';
import { api } from '../api';
import { Status } from '../components/Status';
import { TeamCard } from '../components/TeamCard';
import { useApi } from '../useApi';

export function DaysSelect({ days, setDays }: { days: number; setDays: (d: number) => void }) {
  return (
    <label>Window{' '}
      <select value={days} onChange={(e) => setDays(Number(e.target.value))}>
        {[3, 7, 14, 30].map((d) => <option key={d} value={d}>Last {d} days</option>)}
      </select>
    </label>
  );
}

export function TeamsPage({ format }: { format: string }) {
  const [days, setDays] = useState(7);
  const [minGames, setMinGames] = useState(5);
  const state = useApi(() => api.teams(format, days, minGames), [format, days, minGames]);

  return (
    <>
      <div className="filters">
        <DaysSelect days={days} setDays={setDays} />
        <label>Min games{' '}
          <select value={minGames} onChange={(e) => setMinGames(Number(e.target.value))}>
            {[1, 3, 5, 10, 20].map((n) => <option key={n} value={n}>{n}</option>)}
          </select>
        </label>
      </div>
      <Status state={state} empty={(d) => d.teams.length === 0}>
        {(d) => (
          <>
            <p className="muted small">From {d.totalTeams.toLocaleString()} teams seen in rated replays (two per battle). Ties don't count toward win rate.</p>
            <div className="stack">{d.teams.map((t) => <TeamCard key={t.key} format={format} group={t} />)}</div>
          </>
        )}
      </Status>
    </>
  );
}
