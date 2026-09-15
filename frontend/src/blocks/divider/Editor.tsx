import type { BlockEditorProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';

export function DividerEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const props = block.props;

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="text-sm">{t('dividerEditor.style')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.style ?? 'solid')}
          onChange={(e) => onChange({ ...props, style: e.target.value })}
        >
          <option value="solid">{t('dividerEditor.style.solid')}</option>
          <option value="dashed">{t('dividerEditor.style.dashed')}</option>
          <option value="dotted">{t('dividerEditor.style.dotted')}</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">{t('dividerEditor.color')}</span>
        <input
          type="color"
          className="mt-1 h-8 w-16 rounded border"
          value={String(props.color ?? '#e5e7eb')}
          onChange={(e) => onChange({ ...props, color: e.target.value })}
        />
      </label>
    </div>
  );
}