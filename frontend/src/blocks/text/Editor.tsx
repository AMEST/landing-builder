import type { BlockEditorProps } from '../../shared/blocks/types';
import { RichTextEditor } from '../../shared/ui/RichTextEditor';
import { useT } from '../../i18n';

export function TextEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const props = block.props;
  const html = String(props.html ?? '');
  const align = String(props.align ?? 'left');

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="mb-1 block text-sm">{t('textEditor.content')}</span>
        <RichTextEditor value={html} onChange={(value) => onChange({ ...props, html: value })} />
      </label>
      <label className="block">
        <span className="text-sm">{t('textEditor.h2Size')}</span>
        <input
          type="number"
          min={8}
          max={96}
          className="mt-1 w-full rounded border p-2 text-sm"
          value={Number(props.h2Size ?? 24)}
          onChange={(e) => onChange({ ...props, h2Size: Number(e.target.value) })}
        />
      </label>
      <label className="block">
        <span className="text-sm">{t('textEditor.h3Size')}</span>
        <input
          type="number"
          min={8}
          max={96}
          className="mt-1 w-full rounded border p-2 text-sm"
          value={Number(props.h3Size ?? 20)}
          onChange={(e) => onChange({ ...props, h3Size: Number(e.target.value) })}
        />
      </label>
      <label className="block">
        <span className="text-sm">{t('textEditor.bodySize')}</span>
        <input
          type="number"
          min={8}
          max={96}
          className="mt-1 w-full rounded border p-2 text-sm"
          value={Number(props.bodySize ?? 16)}
          onChange={(e) => onChange({ ...props, bodySize: Number(e.target.value) })}
        />
      </label>
      <label className="block">
        <span className="text-sm">{t('textEditor.color')}</span>
        <input
          type="color"
          className="mt-1 h-8 w-16 rounded border"
          value={String(props.color ?? '#000000')}
          onChange={(e) => onChange({ ...props, color: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">{t('textEditor.align')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={align}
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