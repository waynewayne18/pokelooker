const BASE = (import.meta.env.VITE_API_BASE as string | undefined) ?? '/api';

export interface NamedShare { name: string; share: number }
export interface Counter { name: string; score: number; matchups: number }

export interface FormatInfo { format: string; months: string[]; cutoffs: number[]; replays: number; latestReplay: string | null }

export interface TopRow { rank: number; pokemon: string; slug: string; usage: number; rawCount: number; usageChange: number | null; previousRank: number | null }
export interface TopResponse { format: string; month: string; cutoff: number; battles: number; previousMonth: string | null; pokemon: TopRow[] }

export interface PokemonDetail {
  pokemon: string; slug: string; format: string; month: string; cutoff: number; rank: number; usage: number;
  abilities: NamedShare[]; items: NamedShare[]; moves: NamedShare[]; teraTypes: NamedShare[];
  spreads: { spread: string; share: number }[]; teammates: NamedShare[]; counters: Counter[];
  replays: { days: number; games: number; winRate: number | null; teamShare: number | null };
  export: string;
}

export interface Group { pokemon: string[]; key: string; games: number; wins: number; losses: number; winRate: number; usage: number }
export interface TeamsResponse { format: string; days: number; totalTeams: number; teams: Group[] }
export interface CoresResponse { format: string; size: number; days: number; totalTeams: number; cores: Group[] }

export interface TrendEntry { pokemon: string; from: number; to: number; change: number; series: { period: string; usage: number }[] }
export interface TrendReport { fromPeriod: string; toPeriod: string; risers: TrendEntry[]; fallers: TrendEntry[] }
export interface MonthlyTrends { format: string; cutoff: number; report: TrendReport }
export interface WeeklyTrends { format: string; games: number; weeks: { week: string; games: number }[]; report: TrendReport }

export class ApiError extends Error {
  constructor(public status: number, message: string) { super(message); }
}

async function get<T>(path: string, params: Record<string, string | number | undefined> = {}): Promise<T> {
  const qs = new URLSearchParams();
  for (const [k, v] of Object.entries(params)) if (v !== undefined && v !== '') qs.set(k, String(v));
  const url = `${BASE}${path}${qs.size ? `?${qs}` : ''}`;
  const res = await fetch(url);
  if (!res.ok) {
    let detail = res.statusText;
    try { detail = (await res.json()).detail ?? detail; } catch { /* not JSON */ }
    throw new ApiError(res.status, detail);
  }
  return (res.headers.get('content-type') ?? '').includes('json') ? res.json() : (res.text() as unknown as T);
}

export const api = {
  formats: () => get<FormatInfo[]>('/formats'),
  top: (format: string, month?: string, limit = 50) => get<TopResponse>(`/formats/${format}/top`, { month, limit }),
  pokemon: (format: string, name: string, month?: string) => get<PokemonDetail>(`/formats/${format}/pokemon/${encodeURIComponent(name)}`, { month }),
  teams: (format: string, days: number, minGames: number) => get<TeamsResponse>(`/formats/${format}/teams`, { days, minGames, limit: 30 }),
  cores: (format: string, size: number, days: number, minGames: number) => get<CoresResponse>(`/formats/${format}/cores`, { size, days, minGames, limit: 40 }),
  monthlyTrends: (format: string, months: number) => get<MonthlyTrends>(`/formats/${format}/trends`, { months, limit: 10 }),
  weeklyTrends: (format: string, weeks: number) => get<WeeklyTrends>(`/formats/${format}/trends/weekly`, { weeks, limit: 10 }),
  exportTeam: (format: string, team: string[]) => get<string>(`/formats/${format}/export`, { team: team.join(',') }),
};
