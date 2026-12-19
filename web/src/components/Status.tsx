import type { Loadable } from '../useApi';
import type { ReactNode } from 'react';

/** Loading / error / empty states shared by every page. */
export function Status<T>({ state, empty, children }: { state: Loadable<T>; empty?: (d: T) => boolean; children: (d: T) => ReactNode }) {
  if (state.error) return <div className="notice">{state.error.message}</div>;
  if (!state.data) return <div className="notice muted">Loading…</div>;
  if (empty?.(state.data)) return <div className="notice muted">No data for these filters yet.</div>;
  return <div className={state.loading ? 'stale' : undefined}>{children(state.data)}</div>;
}
