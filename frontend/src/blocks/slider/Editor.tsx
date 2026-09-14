import type { BlockEditorProps } from '../../shared/blocks/types';

export function SliderEditor({ block, onChange }: BlockEditorProps) {
  const props = block.props;
  const images = Array.isArray(props.images) ? (props.images as string[]) : [];

  const setImages = (next: string[]) => onChange({ ...props, images: next });

  return (
    <div className="space-y-3">
      <span className="text-sm">Изображения (URL, по одному в строке)</span>
      <textarea
        className="mt-1 w-full rounded border p-2 font-mono text-sm"
        rows={6}
        value={images.join('\n')}
        onChange={(e) => setImages(e.target.value.split('\n').filter((s) => s.trim().length > 0))}
      />
      <label className="flex items-center gap-2 text-sm">
        <input
          type="checkbox"
          checked={Boolean(props.autoplay)}
          onChange={(e) => onChange({ ...props, autoplay: e.target.checked })}
        />
        Автопрокрутка
      </label>
      <label className="block">
        <span className="text-sm">Интервал (мс)</span>
        <input
          type="number"
          className="mt-1 w-full rounded border p-2 text-sm"
          value={Number(props.interval ?? 5000)}
          onChange={(e) => onChange({ ...props, interval: Number(e.target.value) })}
        />
      </label>
    </div>
  );
}