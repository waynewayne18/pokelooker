import { pct } from '../format';

/** A set-card list: name, a thin meter for its share, and the share as text. */
export function ShareList({ title, rows, max = 8, onSelect }: {
  title: string;
  rows: { name: string; share: number }[];
  max?: number;
  onSelect?: (name: string) => void;
}) {
  const shown = rows.slice(0, max);
  const top = Math.max(1, ...shown.map((r) => r.share));
  return (
    <section className="card">
      <h3>{title}</h3>
      {shown.length === 0 ? <p className="muted small">No data</p> : (
        <ul className="share-list">
          {shown.map((r) => (
            <li key={r.name} title={`${r.name}: ${pct(r.share)}`}>
              {onSelect ? <button className="link" onClick={() => onSelect(r.name)}>{r.name}</button> : <span>{r.name}</span>}
              <span className="meter" aria-hidden><span style={{ width: `${(r.share / top) * 100}%` }} /></span>
              <span className="num">{pct(r.share)}</span>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
