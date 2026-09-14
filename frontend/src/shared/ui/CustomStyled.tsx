import type { ReactNode } from 'react';
import { parseCssText } from './css';

export function CustomStyled({ props, children }: { props: Record<string, unknown>; children: ReactNode }) {
  const customClass = String(props.customClass ?? '').trim();
  const customStyle = parseCssText(String(props.customStyle ?? ''));
  const hasCustom = customClass !== '' || Object.keys(customStyle).length > 0;
  if (!hasCustom) return <>{children}</>;
  return (
    <div className={customClass || undefined} style={customStyle}>
      {children}
    </div>
  );
}