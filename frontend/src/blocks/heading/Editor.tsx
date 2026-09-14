import type { BlockEditorProps } from '../../shared/blocks/types';

export function HeadingEditor({ block, onChange }: BlockEditorProps) {
  const props = block.props;

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="text-sm">Текст</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.text ?? '')}
          onChange={(e) => onChange({ ...props, text: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">Уровень</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={Number(props.level ?? 2)}
          onChange={(e) => onChange({ ...props, level: Number(e.target.value) })}
        >
          <option value={1}>H1</option>
          <option value={2}>H2</option>
          <option value={3}>H3</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">Цвет текста</span>
        <input
          type="color"
          className="mt-1 h-8 w-16 rounded border"
          value={String(props.color ?? '#000000')}
          onChange={(e) => onChange({ ...props, color: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">Выравнивание</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.align ?? 'left')}
          onChange={(e) => onChange({ ...props, align: e.target.value })}
        >
          <option value="left">Слева</option>
          <option value="center">По центру</option>
          <option value="right">Справа</option>
        </select>
      </label>
    </div>
  );
}