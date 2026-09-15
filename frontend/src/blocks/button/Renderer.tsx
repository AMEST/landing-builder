import type { BlockRenderProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';

const variantClass: Record<string, string> = {
  primary: 'bg-blue-600 text-white hover:bg-blue-700',
  secondary: 'bg-gray-100 text-gray-800 hover:bg-gray-200',
  outline: 'border border-gray-300 text-gray-700 hover:bg-gray-50',
};

const sizeClass: Record<string, string> = {
  sm: 'px-3 py-1.5 text-sm',
  md: 'px-5 py-2.5 text-base',
  lg: 'px-7 py-3.5 text-lg',
};

export function ButtonRenderer({ props }: BlockRenderProps) {
  const t = useT();
  const label = String(props.label ?? t('buttonRenderer.defaultLabel'));
  const href = String(props.href ?? '#');
  const variant = variantClass[String(props.variant ?? 'primary')] ?? variantClass.primary;
  const size = sizeClass[String(props.size ?? 'md')] ?? sizeClass.md;

  return (
    <a
      href={href}
      className={`inline-block rounded font-medium text-center transition-colors ${variant} ${size}`}
    >
      {label}
    </a>
  );
}