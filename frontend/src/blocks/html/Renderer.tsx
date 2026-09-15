import { useEffect, useMemo, useRef } from 'react';
import DOMPurify from 'dompurify';
import type { BlockRenderProps } from '../../shared/blocks/types';
import { usePublicSettings } from '../../features/settings/useSiteSettings';

export function HtmlRenderer({ props }: BlockRenderProps) {
  const ref = useRef<HTMLDivElement>(null);
  const { data } = usePublicSettings();
  const allowUnsafe = data?.allowUnsafeHtml === true;
  const raw = String(props.raw ?? '');

  const html = useMemo(
    () => (allowUnsafe ? raw : DOMPurify.sanitize(raw, { USE_PROFILES: { html: true } })),
    [raw, allowUnsafe],
  );

  useEffect(() => {
    const el = ref.current;
    if (!el || !allowUnsafe) return;
    const scripts = el.querySelectorAll('script');
    scripts.forEach((old) => {
      const fresh = document.createElement('script');
      for (const attr of Array.from(old.attributes)) fresh.setAttribute(attr.name, attr.value);
      fresh.textContent = old.textContent;
      old.parentNode?.replaceChild(fresh, old);
    });
  }, [html, allowUnsafe]);

  if (!html) return null;

  return <div ref={ref} dangerouslySetInnerHTML={{ __html: html }} />;
}