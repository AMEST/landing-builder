import type { BlockRenderProps } from '../../shared/blocks/types';

export function IframeRenderer({ props }: BlockRenderProps) {
  const src = String(props.src ?? '');
  if (!src) return null;

  const height = Number(props.height ?? 400);
  const allowFullscreen = Boolean(props.allowFullscreen);

  return (
    <iframe
      src={src}
      height={height}
      className="w-full border-0"
      allowFullScreen={allowFullscreen}
      loading="lazy"
    />
  );
}