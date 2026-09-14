import type { CSSProperties } from 'react';
import type { BlockRenderProps } from '../../shared/blocks/types';

export function DividerRenderer({ props }: BlockRenderProps) {
  const style = String(props.style ?? 'solid') as CSSProperties['borderTopStyle'];
  const color = String(props.color ?? '#e5e7eb');

  return <hr className="my-4 border-0 border-t" style={{ borderTopWidth: 1, borderTopStyle: style, borderTopColor: color }} />;
}