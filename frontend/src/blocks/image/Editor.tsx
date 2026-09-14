import { useState } from 'react';
import type { BlockEditorProps } from '../../shared/blocks/types';
import { MediaPickerModal } from '../../features/media/MediaPickerModal';

export function ImageEditor({ block, onChange }: BlockEditorProps) {
  const props = block.props;
  const [pickerOpen, setPickerOpen] = useState(false);

  return (
    <div className="space-y-3">
      <div className="flex gap-2">
        <label className="block flex-1">
          <span className="text-sm">URL</span>
          <input
            className="mt-1 w-full rounded border p-2 text-sm"
            value={String(props.src ?? '')}
            placeholder="/api/media/..."
            onChange={(e) => onChange({ ...props, src: e.target.value })}
          />
        </label>
        <button
          type="button"
          onClick={() => setPickerOpen(true)}
          className="mt-6 shrink-0 rounded bg-gray-100 px-3 py-2 text-sm hover:bg-gray-200"
        >
          Выбрать
        </button>
      </div>
      <label className="block">
        <span className="text-sm">Alt</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.alt ?? '')}
          onChange={(e) => onChange({ ...props, alt: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">Ширина (%)</span>
        <input
          type="number"
          className="mt-1 w-full rounded border p-2 text-sm"
          value={Number(props.width ?? 100)}
          onChange={(e) => onChange({ ...props, width: Number(e.target.value) })}
        />
      </label>
      <label className="block">
        <span className="text-sm">Радиус скругления (px)</span>
        <input
          type="number"
          className="mt-1 w-full rounded border p-2 text-sm"
          value={Number(props.radius ?? 0)}
          onChange={(e) => onChange({ ...props, radius: Number(e.target.value) })}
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
      {pickerOpen && (
        <MediaPickerModal
          onClose={() => setPickerOpen(false)}
          onSelect={(url) => {
            onChange({ ...props, src: url });
            setPickerOpen(false);
          }}
        />
      )}
    </div>
  );
}