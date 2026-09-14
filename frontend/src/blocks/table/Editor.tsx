import type { BlockEditorProps } from '../../shared/blocks/types';

export function TableEditor({ block, onChange }: BlockEditorProps) {
  const props = block.props;
  const rows = Array.isArray(props.rows) ? (props.rows as string[][]) : [[]];

  const updateCell = (r: number, c: number, value: string) => {
    const next = rows.map((row, ri) =>
      ri === r ? row.map((cell, ci) => (ci === c ? value : cell)) : row,
    );
    onChange({ ...props, rows: next });
  };

  const addRow = () => onChange({ ...props, rows: [...rows, Array(rows[0]?.length ?? 1).fill('')] });
  const addCol = () => onChange({ ...props, rows: rows.map((row) => [...row, '']) });

  return (
    <div className="space-y-3">
      <span className="text-sm">Содержимое таблицы</span>
      <div className="space-y-1">
        {rows.map((row, r) => (
          <div key={r} className="flex gap-1">
            {row.map((cell, c) => (
              <input
                key={c}
                className="w-full rounded border p-1 text-xs"
                value={cell}
                onChange={(e) => updateCell(r, c, e.target.value)}
              />
            ))}
          </div>
        ))}
      </div>
      <div className="flex gap-2">
        <button type="button" className="rounded bg-gray-100 px-3 py-1.5 text-xs hover:bg-gray-200" onClick={addRow}>
          + Строка
        </button>
        <button type="button" className="rounded bg-gray-100 px-3 py-1.5 text-xs hover:bg-gray-200" onClick={addCol}>
          + Колонка
        </button>
      </div>
      <label className="flex items-center gap-2 text-sm">
        <input
          type="checkbox"
          checked={Boolean(props.header)}
          onChange={(e) => onChange({ ...props, header: e.target.checked })}
        />
        Первая строка — шапка
      </label>
      <label className="flex items-center gap-2 text-sm">
        <input
          type="checkbox"
          checked={Boolean(props.border)}
          onChange={(e) => onChange({ ...props, border: e.target.checked })}
        />
        Границы
      </label>
    </div>
  );
}