export const pct = (x: number | null | undefined, digits = 1) =>
  x === null || x === undefined ? '–' : `${(x * 100).toFixed(digits)}%`;

export const signedPts = (x: number | null | undefined) => {
  if (x === null || x === undefined) return '–';
  const v = x * 100;
  if (Math.abs(v) < 0.05) return '0.0';
  return `${v > 0 ? '▲' : '▼'} ${Math.abs(v).toFixed(1)}`;
};

const HYPHENATED = new Set(['hooh', 'porygonz', 'jangmoo', 'hakamoo', 'kommoo', 'chiyu', 'tinglu', 'wochien', 'chienpao']);
const toId = (s: string) => s.toLowerCase().replace(/[^a-z0-9]/g, '');

/** Showdown sprite id: base species id, plus "-forme" for alternate formes. */
export function spriteId(name: string): string {
  const id = toId(name);
  if (HYPHENATED.has(id)) return id;
  const dash = name.indexOf('-');
  return dash < 0 ? id : `${toId(name.slice(0, dash))}-${toId(name.slice(dash + 1))}`;
}

export const spriteUrl = (name: string) => `https://play.pokemonshowdown.com/sprites/gen5/${spriteId(name)}.png`;

export const formatLabel = (f: string) => f.replace(/^gen(\d+)/, 'Gen $1 ').replace(/ou$/, 'OU').replace(/uu$/, 'UU').replace(/ubers$/, 'Ubers').replace(/nationaldex/, 'National Dex ');
