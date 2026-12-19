import { Line, LineChart, ResponsiveContainer, Tooltip, YAxis } from 'recharts';
import { pct } from '../format';

/** Tiny single-series line of usage over periods, with a hover tooltip. */
export function Sparkline({ series }: { series: { period: string; usage: number }[] }) {
  return (
    <div className="sparkline">
      <ResponsiveContainer width="100%" height={32}>
        <LineChart data={series} margin={{ top: 4, right: 4, bottom: 4, left: 4 }}>
          <YAxis hide domain={[0, 'dataMax']} />
          <Tooltip
            cursor={{ stroke: 'var(--grid)' }}
            contentStyle={{ background: 'var(--surface-2)', border: '1px solid var(--grid)', fontSize: 12 }}
            labelFormatter={(_, p) => p?.[0]?.payload?.period ?? ''}
            formatter={(v: number) => [pct(v), 'Usage']}
          />
          <Line type="monotone" dataKey="usage" stroke="var(--series-1)" strokeWidth={2} dot={{ r: 2 }} activeDot={{ r: 4 }} isAnimationActive={false} />
        </LineChart>
      </ResponsiveContainer>
    </div>
  );
}
