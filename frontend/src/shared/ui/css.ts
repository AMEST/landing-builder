import type { CSSProperties } from 'react';

export function parseCssText(css: string): CSSProperties {
  const out: Record<string, string> = {};
  for (const decl of css.split(';')) {
    const idx = decl.indexOf(':');
    if (idx < 0) continue;
    const prop = camelize(decl.slice(0, idx).trim());
    const value = decl.slice(idx + 1).trim();
    if (!prop || !value) continue;
    out[prop] = value;
  }
  return out as CSSProperties;
}

function camelize(key: string): string {
  return key.replace(/-([a-z])/g, (_, c: string) => c.toUpperCase());
}