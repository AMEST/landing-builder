import { useT } from '../../i18n';

export function CustomStyleEditor({
  props,
  onChange,
}: {
  props: Record<string, unknown>;
  onChange: (props: Record<string, unknown>) => void;
}) {
  const t = useT();
  return (
    <div className="space-y-3 border-t border-gray-200 pt-3">
      <label className="block">
        <span className="text-sm">{t('customStyle.customClass')}</span>
        <input
          className="mt-1 w-full rounded border p-2 font-mono text-xs"
          value={String(props.customClass ?? '')}
          placeholder={t('customStyle.customClassPlaceholder')}
          onChange={(e) => onChange({ ...props, customClass: e.target.value })}
        />
        <span className="mt-1 block text-[11px] text-gray-400">
          {t('customStyle.customClassHint')}
        </span>
      </label>
      <label className="block">
        <span className="text-sm">{t('customStyle.customStyle')}</span>
        <textarea
          className="mt-1 h-24 w-full resize-y rounded border p-2 font-mono text-xs"
          value={String(props.customStyle ?? '')}
          placeholder={t('customStyle.customStyleHint')}
          onChange={(e) => onChange({ ...props, customStyle: e.target.value })}
        />
        <span className="mt-1 block text-[11px] text-gray-400">
          {t('customStyle.customStyleHint2')}
        </span>
      </label>
    </div>
  );
}