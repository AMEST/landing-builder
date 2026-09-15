import type { BlockEditorProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';

export function ButtonEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const props = block.props;

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="text-sm">{t('buttonEditor.text')}</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.label ?? '')}
          onChange={(e) => onChange({ ...props, label: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">{t('buttonEditor.link')}</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.href ?? '')}
          onChange={(e) => onChange({ ...props, href: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">{t('buttonEditor.style')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.variant ?? 'primary')}
          onChange={(e) => onChange({ ...props, variant: e.target.value })}
        >
          <option value="primary">{t('buttonEditor.variant.primary')}</option>
          <option value="secondary">{t('buttonEditor.variant.secondary')}</option>
          <option value="outline">{t('buttonEditor.variant.outline')}</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">{t('buttonEditor.size')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.size ?? 'md')}
          onChange={(e) => onChange({ ...props, size: e.target.value })}
        >
          <option value="sm">S</option>
          <option value="md">M</option>
          <option value="lg">L</option>
        </select>
      </label>
    </div>
  );
}