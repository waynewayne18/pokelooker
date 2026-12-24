import { useState } from 'react';
import { api, type Group } from '../api';
import { pct } from '../format';
import { href } from '../router';
import { Sprite } from './Sprite';

export function TeamCard({ format, group, showExport = true }: { format: string; group: Group; showExport?: boolean }) {
  const [status, setStatus] = useState<string>();

  const copy = async () => {
    try {
      const paste = await api.exportTeam(format, group.pokemon);
      await navigator.clipboard.writeText(paste);
      setStatus('Copied. Sets use the most common choices for each Pokémon, so check them before you play.');
    } catch (e) {
      setStatus(`Couldn't copy: ${(e as Error).message}`);
    }
  };

  return (
    <article className="card team-card">
      <div className="team-mons">
        {group.pokemon.map((p) => (
          <a key={p} href={href(format, 'pokemon', p)} className="team-mon" title={p}>
            <Sprite name={p} size={56} />
            <span className="small">{p}</span>
          </a>
        ))}
      </div>
      <div className="team-stats">
        <span><strong>{group.games}</strong> games</span>
        <span><strong>{pct(group.winRate)}</strong> win rate <span className="muted">({group.wins}–{group.losses})</span></span>
        <span className="muted">{pct(group.usage)} of teams</span>
        {showExport && <button onClick={copy}>Copy team</button>}
      </div>
      {status && <p className="small muted" role="status">{status}</p>}
    </article>
  );
}
