import type { CSSProperties } from 'react';
import DOMPurify from 'dompurify';
import type { BlockRenderProps } from '../../shared/blocks/types';

const alignClass: Record<string, string> = {
  left: 'text-left',
  center: 'text-center',
  right: 'text-right',
};

export function TextRenderer({ props }: BlockRenderProps) {
  const html = DOMPurify.sanitize(String(props.html ?? '<p></p>'), {
    USE_PROFILES: { html: true },
  });
  const align = alignClass[String(props.align ?? 'left')] ?? 'text-left';
  const color = String(props.color ?? '#000000');

  const style = {
    color,
    '--tw-prose-body': color,
    '--tw-prose-headings': color,
    '--tw-prose-bold': color,
    '--tw-prose-links': color,
    '--tw-prose-lead': color,
    '--tw-prose-quotes': color,
    '--tw-prose-counters': color,
    '--tw-prose-captions': color,
  } as CSSProperties;

  return (
    <div
      className={`prose max-w-none ${align}`}
      style={style}
      dangerouslySetInnerHTML={{ __html: html }}
    />
  );
}