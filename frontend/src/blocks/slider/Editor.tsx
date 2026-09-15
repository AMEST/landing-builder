import type { BlockEditorProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';

export function SliderEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const props = block.props;
  const images = Array.isArray(props.images) ? (props.images as string[]) : [];

  const setImages = (next: string[]) => onChange({ ...props, images: next });

  return (
    <div className="space-y-3">
      <span className="text-sm">{t('sliderEditor.imagesHint')}</span>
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
        {t('sliderEditor.autoplay')}
      </label>
      <label className="block">
        <span className="text-sm">{t('sliderEditor.interval')}</span>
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