import { useState } from 'react';
import { spriteUrl } from '../format';

export function Sprite({ name, size = 40 }: { name: string; size?: number }) {
  const [failed, setFailed] = useState(false);
  if (failed) return <span className="sprite sprite-missing" style={{ width: size, height: size }} aria-hidden />;
  return (
    <img className="sprite" src={spriteUrl(name)} alt="" width={size} height={size} loading="lazy" onError={() => setFailed(true)} />
  );
}
