import type { ReactNode } from 'react';
import type { BlockRenderProps } from '../../shared/blocks/types';

const ratioClass: Record<string, string> = {
  '50/50': 'md:grid-cols-2',
  '30/70': 'md:grid-cols-[3fr_7fr]',
  '70/30': 'md:grid-cols-[7fr_3fr]',
};

const equalColsClass: Record<string, string> = {
  2: 'md:grid-cols-2',
  3: 'md:grid-cols-3',
  4: 'md:grid-cols-4',
  5: 'md:grid-cols-5',
  6: 'md:grid-cols-6',
};

export function ColumnsRenderer({ props, children }: BlockRenderProps & { children?: ReactNode }) {
  const ratio = String(props.ratio ?? 'equal');
  const gap = Number(props.gap ?? 24);
  const childrenArray = Array.isArray(children) ? children : children ? [children] : [];

  let gridClass: string;
  if (ratio === 'equal') {
    const columns = Math.min(6, Math.max(2, Number(props.columns ?? 2)));
    gridClass = equalColsClass[columns] ?? 'md:grid-cols-2';
  } else {
    gridClass = ratioClass[ratio] ?? 'md:grid-cols-2';
  }

  return (
    <div className={`grid grid-cols-1 ${gridClass}`} style={{ gap: `${gap}px` }}>
      {childrenArray.map((child, i) => (
        <div key={i} className="min-w-0">{child}</div>
      ))}
    </div>
  );
}