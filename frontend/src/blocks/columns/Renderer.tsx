import type { ReactNode } from 'react';
import type { BlockRenderProps } from '../../shared/blocks/types';

const ratioClass: Record<string, string> = {
  '50/50': 'md:grid-cols-2',
  '30/70': 'md:grid-cols-[3fr_7fr]',
  '70/30': 'md:grid-cols-[7fr_3fr]',
};

export function ColumnsRenderer({ props, children }: BlockRenderProps & { children?: ReactNode }) {
  const ratio = ratioClass[String(props.ratio ?? '50/50')] ?? 'md:grid-cols-2';
  const gap = Number(props.gap ?? 24);
  const childrenArray = Array.isArray(children) ? children : children ? [children] : [];

  return (
    <div className={`grid grid-cols-1 ${ratio}`} style={{ gap: `${gap}px` }}>
      {childrenArray.map((child, i) => (
        <div key={i} className="min-w-0">{child}</div>
      ))}
    </div>
  );
}