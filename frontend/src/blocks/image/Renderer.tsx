import type { BlockRenderProps } from '../../shared/blocks/types';

const alignClass: Record<string, string> = {
  left: 'text-left',
  center: 'text-center',
  right: 'text-right',
};

export function ImageRenderer({ props }: BlockRenderProps) {
  const src = String(props.src ?? '');
  if (!src) return null;

  const width = props.width ? `${props.width}${typeof props.width === 'number' ? 'px' : ''}` : undefined;
  const radius = props.radius ? Number(props.radius) : 0;
  const align = alignClass[String(props.align ?? 'left')] ?? 'text-left';

  return (
    <div className={align}>
      <img
        src={src}
        alt={String(props.alt ?? '')}
        style={{ width, borderRadius: `${radius}px` }}
        className="max-w-full h-auto"
        loading="lazy"
      />
    </div>
  );
}