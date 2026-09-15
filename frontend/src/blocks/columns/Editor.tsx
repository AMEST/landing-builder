import type { BlockEditorProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';

export function ColumnsEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const props = block.props;

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="text-sm">{t('columnsEditor.ratio')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.ratio ?? '50/50')}
          onChange={(e) => onChange({ ...props, ratio: e.target.value })}
        >
          <option value="50/50">50/50</option>
          <option value="30/70">30/70</option>
          <option value="70/30">70/30</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">{t('columnsEditor.gap')}</span>
        <input
          type="number"
          className="mt-1 w-full rounded border p-2 text-sm"
          value={Number(props.gap ?? 24)}
          onChange={(e) => onChange({ ...props, gap: Number(e.target.value) })}
        />
      </label>
    </div>
  );
}