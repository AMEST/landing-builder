import { useState } from 'react';
import type { BlockEditorProps } from '../../shared/blocks/types';
import { RichTextEditor } from '../../shared/ui/RichTextEditor';
import { ColorField } from '../../shared/ui/ColorField';
import { EditorModal } from '../../shared/ui/EditorModal';
import { Maximize2 } from 'lucide-react';
import { useT } from '../../i18n';

export function TextEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const props = block.props;
  const html = String(props.html ?? '');
  const align = String(props.align ?? 'left');
  const [expanded, setExpanded] = useState(false);

  return (
    <div className="space-y-3">
      <div className="flex items-center justify-between">
        <span className="text-sm">{t('textEditor.content')}</span>
        <button
          type="button"
          onClick={() => setExpanded(true)}
          title={t('editorModal.open')}
          className="flex items-center gap-1 rounded border border-gray-200 px-2 py-1 text-xs text-gray-500 hover:border-blue-400 hover:bg-blue-50 hover:text-blue-600"
        >
          <Maximize2 size={12} />
          {t('textEditor.expand')}
        </button>
      </div>
      <RichTextEditor value={html} onChange={(value) => onChange({ ...props, html: value })} />
      {expanded && (
        <EditorModal title={t('textEditor.expandedTitle')} onClose={() => setExpanded(false)}>
          <RichTextEditor value={html} onChange={(value) => onChange({ ...props, html: value })} />
        </EditorModal>
      )}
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
        <ColorField
          value={String(props.color ?? '#000000')}
          onChange={(color) => onChange({ ...props, color })}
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