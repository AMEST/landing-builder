import type { BlockEditorProps } from '../../shared/blocks/types';
import { ColorField } from '../../shared/ui/ColorField';
import { buttonVariantDefaults } from './Renderer';
import { useT } from '../../i18n';

function darken(hex: string, factor = 0.86): string {
  const m = hex.match(/^#([0-9a-fA-F]{2})([0-9a-fA-F]{2})([0-9a-fA-F]{2})$/);
  if (!m) return hex;
  const to = (n: number) => Math.round(n * factor).toString(16).padStart(2, '0');
  return `#${to(parseInt(m[1], 16))}${to(parseInt(m[2], 16))}${to(parseInt(m[3], 16))}`;
}

export function ButtonEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const props = block.props;
  const customColors = props.customColors === true;

  const enableCustom = () => {
    const defaults = buttonVariantDefaults[String(props.variant ?? 'primary')] ?? buttonVariantDefaults.primary;
    const hoverBgColor = defaults.bg === 'transparent' ? '#f3f4f6' : darken(defaults.bg);
    onChange({
      ...props,
      customColors: true,
      bgColor: defaults.bg,
      textColor: defaults.text,
      borderColor: defaults.border,
      hoverBgColor,
    });
  };

  const disableCustom = () => {
    onChange({
      ...props,
      customColors: false,
      bgColor: '',
      textColor: '',
      borderColor: '',
      hoverBgColor: '',
    });
  };

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="text-sm">{t('buttonEditor.text')}</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.label ?? '')}
          onChange={(e) => onChange({ ...props, label: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">{t('buttonEditor.link')}</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.href ?? '')}
          onChange={(e) => onChange({ ...props, href: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">{t('buttonEditor.style')}</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.variant ?? 'primary')}
          onChange={(e) => onChange({ ...props, variant: e.target.value })}
        >
          <option value="primary">{t('buttonEditor.variant.primary')}</option>
          <option value="secondary">{t('buttonEditor.variant.secondary')}</option>
          <option value="outline">{t('buttonEditor.variant.outline')}</option>
        </select>
      </label>
      <label className="block">
        <span className="text-sm">{t('buttonEditor.size')}</span>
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

      <fieldset className="rounded border border-gray-200 bg-white p-3">
        <legend className="px-1 flex items-center gap-2 text-sm font-medium text-gray-700">
          <input
            type="checkbox"
            checked={customColors}
            onChange={(e) => (e.target.checked ? enableCustom() : disableCustom())}
            className="h-4 w-4"
          />
          {t('buttonEditor.customColors')}
        </legend>

        {customColors && (
          <div className="mt-2 space-y-3">
            <p className="text-xs text-gray-400">{t('buttonEditor.customColorsHint')}</p>
            <label className="block">
              <span className="text-sm">{t('buttonEditor.bgColor')}</span>
              <ColorField
                value={String(props.bgColor ?? '')}
                onChange={(color) => onChange({ ...props, bgColor: color })}
              />
            </label>
            <label className="block">
              <span className="text-sm">{t('buttonEditor.textColor')}</span>
              <ColorField
                value={String(props.textColor ?? '')}
                onChange={(color) => onChange({ ...props, textColor: color })}
              />
            </label>
            <label className="block">
              <span className="text-sm">{t('buttonEditor.borderColor')}</span>
              <ColorField
                value={String(props.borderColor ?? '')}
                onChange={(color) => onChange({ ...props, borderColor: color })}
              />
            </label>
            <label className="block">
              <span className="text-sm">{t('buttonEditor.hoverBgColor')}</span>
              <ColorField
                value={String(props.hoverBgColor ?? '')}
                onChange={(color) => onChange({ ...props, hoverBgColor: color })}
              />
            </label>
            <button
              type="button"
              onClick={disableCustom}
              className="w-full rounded border border-gray-200 px-3 py-2 text-sm text-gray-500 hover:bg-gray-50"
            >
              {t('buttonEditor.resetColors')}
            </button>
          </div>
        )}
      </fieldset>
    </div>
  );
}