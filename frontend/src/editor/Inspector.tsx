import type { Block } from '../shared/types';
import { getBlockDefinition } from '../shared/blocks/registry';
import { CustomStyleEditor } from '../features/customization/CustomStyleEditor';
import { useEditor } from './store';
import { useT, blockLabel } from '../i18n';

export function Inspector() {
  const t = useT();
  const { tree, selectedId, updateBlock, removeBlock } = useEditor();
  if (!tree || !selectedId) {
    return (
      <aside className="w-72 shrink-0 border-l bg-gray-50 p-4">
        <p className="text-sm text-gray-400">{t('inspector.selectBlock')}</p>
      </aside>
    );
  }

  const block = findNode(tree, selectedId);
  if (!block) {
    return (
      <aside className="w-72 shrink-0 border-l bg-gray-50 p-4">
        <p className="text-sm text-gray-400">{t('inspector.blockNotFound')}</p>
      </aside>
    );
  }

  const def = getBlockDefinition(block.type);
  const Editor = def?.editor;

  return (
    <aside className="w-72 shrink-0 overflow-y-auto border-l bg-gray-50 p-4">
      <div className="mb-3 flex items-center justify-between">
        <h3 className="text-sm font-semibold text-gray-600">{def ? blockLabel(t, def.type, def.label) : block.type}</h3>
        <button
          onClick={() => removeBlock(block.id)}
          className="rounded bg-red-50 px-2 py-1 text-xs text-red-600 hover:bg-red-100"
        >
          {t('common.delete')}
        </button>
      </div>
      {Editor ? (
        <>
          <Editor block={block} onChange={(props) => updateBlock(block.id, props)} />
          <CustomStyleEditor props={block.props} onChange={(props) => updateBlock(block.id, props)} />
        </>
      ) : (
        <>
          <p className="text-sm text-gray-400">{t('inspector.noSettings')}</p>
          <CustomStyleEditor props={block.props} onChange={(props) => updateBlock(block.id, props)} />
        </>
      )}
    </aside>
  );
}

function findNode(node: Block, id: string): Block | null {
  if (node.id === id) return node;
  for (const child of node.children ?? []) {
    const found = findNode(child, id);
    if (found) return found;
  }
  return null;
}