import type { BlockEditorProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';

export function ColumnsEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const props = block.props;
  const ratio = String(props.ratio ?? 'equal');

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="text-sm">{t('columnsEditor.ratio')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={ratio}
          onChange={(e) => onChange({ ...props, ratio: e.target.value })}
        >
          <option value="equal">{t('columnsEditor.ratio.equal')}</option>
          <option value="50/50">50/50</option>
          <option value="30/70">30/70</option>
          <option value="70/30">70/30</option>
        </select>
      </label>
      {ratio === 'equal' && (
        <label className="block">
          <span className="text-sm">{t('columnsEditor.columns')}</span>
          <select
            className="mt-1 w-full rounded border p-2 text-sm"
            value={Number(props.columns ?? 2)}
            onChange={(e) => onChange({ ...props, columns: Number(e.target.value) })}
          >
            <option value={2}>2</option>
            <option value={3}>3</option>
            <option value={4}>4</option>
            <option value={5}>5</option>
            <option value={6}>6</option>
          </select>
        </label>
      )}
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