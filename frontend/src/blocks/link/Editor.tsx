import type { BlockEditorProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';

export function LinkEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const props = block.props;

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="text-sm">{t('linkEditor.text')}</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.label ?? '')}
          onChange={(e) => onChange({ ...props, label: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">{t('linkEditor.link')}</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.href ?? '')}
          onChange={(e) => onChange({ ...props, href: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">{t('linkEditor.openIn')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.target ?? '_self')}
          onChange={(e) => onChange({ ...props, target: e.target.value })}
        >
          <option value="_self">{t('linkEditor.openSelf')}</option>
          <option value="_blank">{t('linkEditor.openBlank')}</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">{t('linkEditor.color')}</span>
        <input
          type="color"
          className="mt-1 h-8 w-16 rounded border"
          value={String(props.color ?? '#2563eb')}
          onChange={(e) => onChange({ ...props, color: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">{t('linkEditor.underline')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.underline ?? 'underline')}
          onChange={(e) => onChange({ ...props, underline: e.target.value })}
        >
          <option value="underline">{t('linkEditor.underlined')}</option>
          <option value="none">{t('linkEditor.noUnderline')}</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">{t('linkEditor.align')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.align ?? 'left')}
          onChange={(e) => onChange({ ...props, align: e.target.value })}
        >
          <option value="left">{t('blockEditor.align.left')}</option>
          <option value="center">{t('blockEditor.align.center')}</option>
          <option value="right">{t('blockEditor.align.right')}</option>
        </select>
      </label>
    </div>
  );
}