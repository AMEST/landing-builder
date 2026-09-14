const CUSTOM_STYLE_HINT =
  'CSS-декларации, например: color: red; margin-top: 24px;';

export function CustomStyleEditor({
  props,
  onChange,
}: {
  props: Record<string, unknown>;
  onChange: (props: Record<string, unknown>) => void;
}) {
  return (
    <div className="space-y-3 border-t border-gray-200 pt-3">
      <label className="block">
        <span className="text-sm">Дополнительные классы</span>
        <input
          className="mt-1 w-full rounded border p-2 font-mono text-xs"
          value={String(props.customClass ?? '')}
          placeholder="my-custom-class"
          onChange={(e) => onChange({ ...props, customClass: e.target.value })}
        />
        <span className="mt-1 block text-[11px] text-gray-400">
          Классы можно объявить в глобальном CSS в настройках сайта. Не применяются в редакторе.
        </span>
      </label>
      <label className="block">
        <span className="text-sm">Кастомный style</span>
        <textarea
          className="mt-1 h-24 w-full resize-y rounded border p-2 font-mono text-xs"
          value={String(props.customStyle ?? '')}
          placeholder={CUSTOM_STYLE_HINT}
          onChange={(e) => onChange({ ...props, customStyle: e.target.value })}
        />
        <span className="mt-1 block text-[11px] text-gray-400">
          Не применяется в редакторе (Canvas), только на публичной странице / в превью.
        </span>
      </label>
    </div>
  );
}