import { useState } from 'react';
import type { BlockEditorProps } from '../../shared/blocks/types';
import { MediaPickerModal } from '../../features/media/MediaPickerModal';
import { useT } from '../../i18n';

function DimensionField({
  label, value, unit, units, onValueChange, onUnitChange,
}: {
  label: string;
  value: string;
  unit: string;
  units: string[];
  onValueChange: (v: string) => void;
  onUnitChange: (v: string) => void;
}) {
  return (
    <div>
      <span className="text-sm">{label}</span>
      <div className="mt-1 flex gap-1">
        <input
          type="number"
          className="w-full rounded border p-2 text-sm"
          value={value}
          placeholder="0"
          onChange={(e) => onValueChange(e.target.value)}
        />
        <select
          className="shrink-0 rounded border p-2 text-sm"
          value={unit}
          onChange={(e) => onUnitChange(e.target.value)}
        >
          {units.map((u) => (
            <option key={u} value={u}>{u}</option>
          ))}
        </select>
      </div>
    </div>
  );
}

export function SectionEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const props = block.props;
  const [pickerOpen, setPickerOpen] = useState(false);
  const backgroundImage = String(props.backgroundImage ?? '');

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="text-sm">{t('sectionEditor.paddingY')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.padding ?? 'md')}
          onChange={(e) => onChange({ ...props, padding: e.target.value })}
        >
          <option value="none">{t('sectionEditor.padding.none')}</option>
          <option value="sm">{t('sectionEditor.padding.sm')}</option>
          <option value="md">{t('sectionEditor.padding.md')}</option>
          <option value="lg">{t('sectionEditor.padding.lg')}</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">{t('sectionEditor.paddingX')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.horizontalPadding ?? 'sm')}
          onChange={(e) => onChange({ ...props, horizontalPadding: e.target.value })}
        >
          <option value="none">{t('sectionEditor.padding.none')}</option>
          <option value="sm">{t('sectionEditor.padding.sm')}</option>
          <option value="md">{t('sectionEditor.padding.md')}</option>
          <option value="lg">{t('sectionEditor.padding.lg')}</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">{t('sectionEditor.centerContent')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.contentAlign ?? 'stretch')}
          onChange={(e) => onChange({ ...props, contentAlign: e.target.value })}
        >
          <option value="stretch">{t('sectionEditor.align.stretch')}</option>
          <option value="center">{t('sectionEditor.align.center')}</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">{t('sectionEditor.background')}</span>
        <input
          type="color"
          className="mt-1 h-8 w-16 rounded border"
          value={String(props.background ?? '#ffffff')}
          onChange={(e) => onChange({ ...props, background: e.target.value })}
        />
      </label>

      <div>
        <span className="text-sm">{t('sectionEditor.bgImage')}</span>
        <div className="mt-1 flex gap-2">
          <input
            className="w-full rounded border p-2 text-sm"
            value={backgroundImage}
            placeholder="/api/media/..."
            onChange={(e) => onChange({ ...props, backgroundImage: e.target.value })}
          />
          <button
            type="button"
            onClick={() => setPickerOpen(true)}
            className="shrink-0 rounded bg-gray-100 px-3 py-2 text-sm hover:bg-gray-200"
          >
            {t('sectionEditor.choose')}
          </button>
        </div>
        {backgroundImage && (
          <img
            src={backgroundImage}
            alt=""
            className="mt-2 h-20 w-full rounded border object-cover"
          />
        )}
      </div>
      {backgroundImage && (
        <label className="block">
          <span className="text-sm">{t('sectionEditor.bgSize')}</span>
          <select
            className="mt-1 w-full rounded border p-2 text-sm"
            value={String(props.backgroundSize ?? 'cover')}
            onChange={(e) => onChange({ ...props, backgroundSize: e.target.value })}
          >
            <option value="cover">{t('sectionEditor.bgSize.cover')}</option>
            <option value="contain">{t('sectionEditor.bgSize.contain')}</option>
          </select>
        </label>
      )}

      <DimensionField
        label={t('sectionEditor.width')}
        value={String(props.width ?? '100')}
        unit={String(props.widthUnit ?? '%')}
        units={['px', '%', 'vw']}
        onValueChange={(v) => onChange({ ...props, width: v })}
        onUnitChange={(v) => onChange({ ...props, widthUnit: v })}
      />
      <DimensionField
        label={t('sectionEditor.minHeight')}
        value={String(props.height ?? '')}
        unit={String(props.heightUnit ?? 'px')}
        units={['px', '%', 'vh']}
        onValueChange={(v) => onChange({ ...props, height: v })}
        onUnitChange={(v) => onChange({ ...props, heightUnit: v })}
      />

      <label className="block">
        <span className="text-sm">{t('sectionEditor.maxWidth')}</span>
        <input
          type="number"
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.maxWidth ?? '1200')}
          onChange={(e) => onChange({ ...props, maxWidth: e.target.value })}
        />
      </label>

      {pickerOpen && (
        <MediaPickerModal
          onClose={() => setPickerOpen(false)}
          onSelect={(url) => {
            onChange({ ...props, backgroundImage: url });
            setPickerOpen(false);
          }}
        />
      )}
    </div>
  );
}