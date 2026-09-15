import type { BlockEditorProps } from '../../shared/blocks/types';
import { usePublicSettings } from '../../features/settings/useSiteSettings';
import { useT } from '../../i18n';

export function HtmlEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const { data } = usePublicSettings();
  const allowUnsafe = data?.allowUnsafeHtml === true;
  const props = block.props;

  return (
    <div className="space-y-3">
      <span className="text-sm">{allowUnsafe ? t('htmlEditor.unsafeHint') : t('htmlEditor.sanitizedHint')}</span>
      <textarea
        className="mt-1 w-full rounded border p-2 font-mono text-sm"
        rows={10}
        value={String(props.raw ?? '')}
        onChange={(e) => onChange({ ...props, raw: e.target.value })}
      />
    </div>
  );
}