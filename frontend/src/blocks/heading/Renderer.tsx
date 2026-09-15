import type { BlockRenderProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';

const alignClass: Record<string, string> = {
  left: 'text-left',
  center: 'text-center',
  right: 'text-right',
};

export function HeadingRenderer({ props }: BlockRenderProps) {
  const t = useT();
  const text = String(props.text ?? t('headingRenderer.defaultLabel'));
  const level = Number(props.level ?? 2);
  const align = alignClass[String(props.align ?? 'left')] ?? 'text-left';
  const textStyle = { color: String(props.color ?? '#000000') };

  const Tag = ({ children }: { children: React.ReactNode }) => {
    switch (level) {
      case 1:
        return <h1 className={`text-4xl font-bold ${align}`} style={textStyle}>{children}</h1>;
      case 3:
        return <h3 className={`text-xl font-semibold ${align}`} style={textStyle}>{children}</h3>;
      default:
        return <h2 className={`text-3xl font-bold ${align}`} style={textStyle}>{children}</h2>;
    }
  };

  return <Tag>{text}</Tag>;
}