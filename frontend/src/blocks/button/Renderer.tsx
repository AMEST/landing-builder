import type { CSSProperties } from 'react';
import type { BlockRenderProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';

const variantClass: Record<string, string> = {
  primary: 'bg-blue-600 text-white hover:bg-blue-700',
  secondary: 'bg-gray-100 text-gray-800 hover:bg-gray-200',
  outline: 'border border-gray-300 text-gray-700 hover:bg-gray-50',
};

export const buttonVariantDefaults: Record<string, { bg: string; text: string; border: string }> = {
  primary: { bg: '#2563eb', text: '#ffffff', border: 'transparent' },
  secondary: { bg: '#f3f4f6', text: '#1f2937', border: 'transparent' },
  outline: { bg: 'transparent', text: '#374151', border: '#d1d5db' },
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
  const variant = String(props.variant ?? 'primary');
  const variantClassForVariant = variantClass[variant] ?? variantClass.primary;
  const size = sizeClass[String(props.size ?? 'md')] ?? sizeClass.md;

  const base = 'inline-block rounded font-medium text-center transition-colors';
  let className = `${base} ${size}`;
  let style: CSSProperties | undefined;

  if (props.customColors === true) {
    const defaults = buttonVariantDefaults[variant] ?? buttonVariantDefaults.primary;
    const vars: Record<string, string> = {
      '--btn-bg': String(props.bgColor ?? defaults.bg),
      '--btn-text': String(props.textColor ?? defaults.text),
      '--btn-border': String(props.borderColor ?? defaults.border),
    };
    if (props.hoverBgColor) vars['--btn-hover'] = String(props.hoverBgColor);
    className += ' btn-custom';
    style = vars as CSSProperties;
  } else {
    className += ` ${variantClassForVariant}`;
  }

  return (
    <a href={href} className={className} style={style}>
      {label}
    </a>
  );
}