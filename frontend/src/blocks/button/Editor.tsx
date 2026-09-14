import type { BlockEditorProps } from '../../shared/blocks/types';

export function ButtonEditor({ block, onChange }: BlockEditorProps) {
  const props = block.props;

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="text-sm">Текст</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.label ?? '')}
          onChange={(e) => onChange({ ...props, label: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">Ссылка</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.href ?? '')}
          onChange={(e) => onChange({ ...props, href: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">Стиль</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.variant ?? 'primary')}
          onChange={(e) => onChange({ ...props, variant: e.target.value })}
        >
          <option value="primary">Основная</option>
          <option value="secondary">Вторичная</option>
          <option value="outline">Контурная</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">Размер</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.size ?? 'md')}
          onChange={(e) => onChange({ ...props, size: e.target.value })}
        >
          <option value="sm">S</option>
          <option value="md">M</option>
          <option value="lg">L</option>
        </select>
      </label>
    </div>
  );
}