import DOMPurify from 'dompurify';
import type { BlockRenderProps } from '../../shared/blocks/types';

export function HtmlRenderer({ props }: BlockRenderProps) {
  const raw = DOMPurify.sanitize(String(props.raw ?? ''), {
    USE_PROFILES: { html: true },
  });
  if (!raw) return null;

  return <div dangerouslySetInnerHTML={{ __html: raw }} />;
}