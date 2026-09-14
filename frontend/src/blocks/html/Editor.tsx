import type { BlockEditorProps } from '../../shared/blocks/types';

export function HtmlEditor({ block, onChange }: BlockEditorProps) {
  const props = block.props;

  return (
    <div className="space-y-3">
      <span className="text-sm">HTML (санитизируется на бэкенде)</span>
      <textarea
        className="mt-1 w-full rounded border p-2 font-mono text-sm"
        rows={10}
        value={String(props.raw ?? '')}
        onChange={(e) => onChange({ ...props, raw: e.target.value })}
      />
    </div>
  );
}