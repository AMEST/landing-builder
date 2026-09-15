import { useT } from '../../i18n';

interface ParsedColor {
  r: number;
  g: number;
  b: number;
  a: number;
}

function parseColor(value: unknown): ParsedColor {
  const v = String(value ?? '#000000').trim();
  let m = v.match(/^#([0-9a-fA-F]{6})([0-9a-fA-F]{2})?$/);
  if (m) {
    return {
      r: parseInt(m[1].slice(0, 2), 16),
      g: parseInt(m[1].slice(2, 4), 16),
      b: parseInt(m[1].slice(4, 6), 16),
      a: m[2] ? parseInt(m[2], 16) / 255 : 1,
    };
  }
  m = v.match(/^#([0-9a-fA-F])([0-9a-fA-F])([0-9a-fA-F])$/);
  if (m) {
    return {
      r: parseInt(m[1] + m[1], 16),
      g: parseInt(m[2] + m[2], 16),
      b: parseInt(m[3] + m[3], 16),
      a: 1,
    };
  }
  m = v.match(/rgba?\(\s*([\d.]+)\s*,\s*([\d.]+)\s*,\s*([\d.]+)(?:\s*,\s*([\d.]+)\s*)?\)/i);
  if (m) {
    return {
      r: clamp(Number(m[1]), 0, 255),
      g: clamp(Number(m[2]), 0, 255),
      b: clamp(Number(m[3]), 0, 255),
      a: m[4] !== undefined ? clamp(Number(m[4]), 0, 1) : 1,
    };
  }
  if (v === 'transparent') return { r: 0, g: 0, b: 0, a: 0 };
  return { r: 0, g: 0, b: 0, a: 1 };
}

function clamp(n: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, n));
}

function toHex6(r: number, g: number, b: number): string {
  const hex = (n: number) => clamp(Math.round(n), 0, 255).toString(16).padStart(2, '0');
  return `#${hex(r)}${hex(g)}${hex(b)}`;
}

function toRgba(r: number, g: number, b: number, a: number): string {
  const alpha = clamp(Math.round(a * 100) / 100, 0, 1);
  return `rgba(${Math.round(r)}, ${Math.round(g)}, ${Math.round(b)}, ${alpha})`;
}

export function ColorField({
  value,
  onChange,
}: {
  value: unknown;
  onChange: (value: string) => void;
}) {
  const t = useT();
  const parsed = parseColor(value);
  const alpha = Math.round(parsed.a * 100);

  return (
    <div className="mt-1 flex items-center gap-2">
      <input
        type="color"
        className="h-8 w-12 shrink-0 rounded border"
        value={toHex6(parsed.r, parsed.g, parsed.b)}
        onChange={(e) => {
          const next = parseColor(e.target.value);
          onChange(toRgba(next.r, next.g, next.b, parsed.a));
        }}
      />
      <input
        type="range"
        min={0}
        max={100}
        step={1}
        value={alpha}
        title={t('colorField.alpha')}
        aria-label={t('colorField.alpha')}
        onChange={(e) => onChange(toRgba(parsed.r, parsed.g, parsed.b, Number(e.target.value) / 100))}
        className="h-2 flex-1 cursor-pointer accent-blue-600"
      />
      <span className="w-9 shrink-0 text-right text-xs tabular-nums text-gray-500">{alpha}%</span>
    </div>
  );
}