import { useState } from 'react';
import type { BlockEditorProps } from '../../shared/blocks/types';
import { usePublicSettings } from '../../features/settings/useSiteSettings';
import { EditorModal } from '../../shared/ui/EditorModal';
import { Maximize2 } from 'lucide-react';
import { useT } from '../../i18n';

export function HtmlEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const { data } = usePublicSettings();
  const allowUnsafe = data?.allowUnsafeHtml === true;
  const props = block.props;
  const [expanded, setExpanded] = useState(false);

  const raw = String(props.raw ?? '');

  return (
    <div className="space-y-3">
      <div className="flex items-center justify-between">
        <span className="text-sm">{allowUnsafe ? t('htmlEditor.unsafeHint') : t('htmlEditor.sanitizedHint')}</span>
        <button
          type="button"
          onClick={() => setExpanded(true)}
          title={t('editorModal.open')}
          className="flex items-center gap-1 rounded border border-gray-200 px-2 py-1 text-xs text-gray-500 hover:border-blue-400 hover:bg-blue-50 hover:text-blue-600"
        >
          <Maximize2 size={12} />
          {t('htmlEditor.expand')}
        </button>
      </div>
      <textarea
        className="mt-1 w-full rounded border p-2 font-mono text-sm"
        rows={10}
        value={raw}
        onChange={(e) => onChange({ ...props, raw: e.target.value })}
      />
      {expanded && (
        <EditorModal title={t('htmlEditor.expandedTitle')} onClose={() => setExpanded(false)}>
          <textarea
            className="w-full min-h-[70vh] resize-none rounded border p-3 font-mono text-sm focus:outline-none focus:ring-1 focus:ring-blue-400"
            value={raw}
            onChange={(e) => onChange({ ...props, raw: e.target.value })}
            spellCheck={false}
          />
        </EditorModal>
      )}
    </div>
  );
}