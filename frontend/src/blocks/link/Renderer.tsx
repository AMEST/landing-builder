import type { BlockRenderProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';

const alignClass: Record<string, string> = {
  left: 'text-left',
  center: 'text-center',
  right: 'text-right',
};

export function LinkRenderer({ props }: BlockRenderProps) {
  const t = useT();
  const label = String(props.label ?? t('linkRenderer.defaultLabel'));
  const href = String(props.href ?? '#');
  const target = String(props.target ?? '_self');
  const align = alignClass[String(props.align ?? 'left')] ?? 'text-left';

  return (
    <div className={align}>
      <a
        href={href}
        target={target}
        style={{
          color: String(props.color ?? '#2563eb'),
          textDecoration: String(props.underline ?? 'underline') === 'none' ? 'none' : 'underline',
        }}
      >
        {label}
      </a>
    </div>
  );
}