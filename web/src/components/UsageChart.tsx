import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { pct } from '../format';

/** Horizontal bars of usage share; one series, so one color and no legend. */
export function UsageChart({ rows, onSelect }: { rows: { pokemon: string; usage: number }[]; onSelect?: (name: string) => void }) {
  return (
    <div className="card chart-card">
      <ResponsiveContainer width="100%" height={rows.length * 26 + 40}>
        <BarChart data={rows} layout="vertical" margin={{ top: 8, right: 24, bottom: 8, left: 8 }} barCategoryGap={2}>
          <CartesianGrid horizontal={false} stroke="var(--grid)" />
          <XAxis type="number" tickFormatter={(v) => pct(v, 0)} stroke="var(--text-secondary)" fontSize={12} />
          <YAxis type="category" dataKey="pokemon" width={130} stroke="var(--text-secondary)" fontSize={12} interval={0} />
          <Tooltip
            cursor={{ fill: 'var(--hover)' }}
            contentStyle={{ background: 'var(--surface-2)', border: '1px solid var(--grid)', fontSize: 12 }}
            formatter={(v: number) => [pct(v, 2), 'Usage']}
          />
          <Bar
            dataKey="usage"
            fill="var(--series-1)"
            radius={[0, 4, 4, 0]}
            cursor={onSelect ? 'pointer' : undefined}
            onClick={(d: { pokemon: string }) => onSelect?.(d.pokemon)}
            isAnimationActive={false}
          />
        </BarChart>
      </ResponsiveContainer>
    </div>
  );
}
