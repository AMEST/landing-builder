import type { BlockEditorProps } from '../../shared/blocks/types';

export function LinkEditor({ block, onChange }: BlockEditorProps) {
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
        <span className="text-sm">Открытие</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.target ?? '_self')}
          onChange={(e) => onChange({ ...props, target: e.target.value })}
        >
          <option value="_self">В этой вкладке</option>
          <option value="_blank">В новой вкладке</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">Цвет текста</span>
        <input
          type="color"
          className="mt-1 h-8 w-16 rounded border"
          value={String(props.color ?? '#2563eb')}
          onChange={(e) => onChange({ ...props, color: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">Подчёркивание</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.underline ?? 'underline')}
          onChange={(e) => onChange({ ...props, underline: e.target.value })}
        >
          <option value="underline">Подчеркнута</option>
          <option value="none">Без подчёркивания</option>
        </select>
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