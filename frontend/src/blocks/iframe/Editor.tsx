import type { BlockEditorProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';

export function IframeEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const props = block.props;

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="text-sm">{t('iframeEditor.src')}</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.src ?? '')}
          onChange={(e) => onChange({ ...props, src: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">{t('iframeEditor.height')}</span>
        <input
          type="number"
          className="mt-1 w-full rounded border p-2 text-sm"
          value={Number(props.height ?? 400)}
          onChange={(e) => onChange({ ...props, height: Number(e.target.value) })}
        />
      </label>
      <label className="flex items-center gap-2 text-sm">
        <input
          type="checkbox"
          checked={Boolean(props.allowFullscreen)}
          onChange={(e) => onChange({ ...props, allowFullscreen: e.target.checked })}
        />
        {t('iframeEditor.fullscreen')}
      </label>
    </div>
  );
}