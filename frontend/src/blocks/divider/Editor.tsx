import type { BlockEditorProps } from '../../shared/blocks/types';

export function DividerEditor({ block, onChange }: BlockEditorProps) {
  const props = block.props;

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="text-sm">Стиль</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.style ?? 'solid')}
          onChange={(e) => onChange({ ...props, style: e.target.value })}
        >
          <option value="solid">Сплошная</option>
          <option value="dashed">Штрих</option>
          <option value="dotted">Точки</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">Цвет</span>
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