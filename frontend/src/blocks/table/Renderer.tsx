import type { BlockRenderProps } from '../../shared/blocks/types';

export function TableRenderer({ props }: BlockRenderProps) {
  const rows = Array.isArray(props.rows) ? (props.rows as string[][]) : [];
  const header = Boolean(props.header);
  const border = Boolean(props.border);
  const firstRow = rows[0] ?? [];
  const bodyRows = header ? rows.slice(1) : rows;

  return (
    <div className="overflow-x-auto">
      <table className={`w-full text-sm ${border ? 'border-collapse' : 'border-separate border-spacing-2'}`}>
        {header && firstRow.length > 0 && (
          <thead>
            <tr>
              {firstRow.map((cell, i) => (
                <th key={i} className={`px-3 py-2 text-left font-semibold ${border ? 'border' : ''} bg-gray-50`}>
                  {cell}
                </th>
              ))}
            </tr>
          </thead>
        )}
        <tbody>
          {bodyRows.map((row, r) => (
            <tr key={r}>
              {row.map((cell, c) => (
                <td key={c} className={`px-3 py-2 ${border ? 'border' : ''}`}>{cell}</td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}