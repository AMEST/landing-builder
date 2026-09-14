import type { ReactNode } from 'react';
import type { BlockRenderProps } from '../../shared/blocks/types';

const paddingClass: Record<string, string> = {
  none: 'py-0',
  sm: 'py-4',
  md: 'py-8',
  lg: 'py-16',
};

const horizontalPaddingClass: Record<string, string> = {
  none: 'px-0',
  sm: 'px-4',
  md: 'px-8',
  lg: 'px-16',
};

export function SectionRenderer({ props, children }: BlockRenderProps & { children?: ReactNode }) {
  const padding = paddingClass[String(props.padding ?? 'md')] ?? 'py-8';
  const horizontalPadding = horizontalPaddingClass[String(props.horizontalPadding ?? 'sm')] ?? 'px-4';
  const centerContent = String(props.contentAlign ?? 'stretch') === 'center';
  const background = String(props.background ?? '#ffffff');
  const backgroundImage = String(props.backgroundImage ?? '');
  const backgroundSize = String(props.backgroundSize ?? 'cover');
  const maxWidth = String(props.maxWidth ?? '1200');
  const width = `${props.width ?? '100'}${props.widthUnit ?? '%'}`;
  const heightVal = String(props.height ?? '').trim();
  const minHeight = heightVal ? `${heightVal}${props.heightUnit ?? 'px'}` : undefined;

  return (
    <section
      className={padding}
      style={{
        display: centerContent ? 'flex' : undefined,
        alignItems: centerContent ? 'center' : undefined,
        justifyContent: centerContent ? 'center' : undefined,
        background,
        backgroundImage: backgroundImage ? `url(${backgroundImage})` : undefined,
        backgroundSize: backgroundImage ? backgroundSize : undefined,
        backgroundRepeat: backgroundImage ? 'no-repeat' : undefined,
        backgroundPosition: backgroundImage ? 'center' : undefined,
        minHeight,
        width,
        marginInline: 'auto',
      }}
    >
      <div className={`${horizontalPadding} mx-auto ${centerContent ? 'w-full' : ''} max-w-full`} style={{ maxWidth: `${maxWidth}px` }}>
        {children}
      </div>
    </section>
  );
}