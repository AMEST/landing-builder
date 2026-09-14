import type { Block } from '../shared/types';
import { getBlockDefinition, registry } from '../shared/blocks/registry';
import { useEditor } from './store';

export function Sidebar() {
  const items = Object.values(registry).sort((a, b) => a.label.localeCompare(b.label, 'ru'));

  const add = (type: string) => {
    const state = useEditor.getState();
    const def = registry[type];
    if (!def || !state.tree) return;
    const parentId = parentForAdd(state.tree, state.selectedId);
    state.addBlock(parentId, def);
  };

  return (
    <aside className="w-64 shrink-0 overflow-y-auto border-r bg-gray-50 p-3">
      <h3 className="mb-2 text-sm font-semibold text-gray-600">Палитра блоков</h3>
      <p className="mb-2 text-xs text-gray-400">
        Вставка — в выбранный контейнер, иначе в корень страницы.
      </p>
      <div className="space-y-1">
        {items.map((def) => (
          <button
            key={def.type}
            onClick={() => add(def.type)}
            className="w-full rounded border border-gray-200 bg-white px-3 py-2 text-left text-sm hover:border-blue-400 hover:bg-blue-50"
          >
            <span className="font-medium">{def.label}</span>
            {def.isContainer && <span className="ml-1 text-xs text-gray-400">(контейнер)</span>}
          </button>
        ))}
      </div>
    </aside>
  );
}

function parentForAdd(tree: Block, selectedId: string | null): string {
  if (!selectedId) return tree.id;
  const selected = findNode(tree, selectedId);
  if (selected) {
    if (getBlockDefinition(selected.type)?.isContainer) return selected.id;
    return findParentId(tree, selectedId) ?? tree.id;
  }
  return tree.id;
}

function findNode(node: Block, id: string): Block | null {
  if (node.id === id) return node;
  for (const child of node.children ?? []) {
    const found = findNode(child, id);
    if (found) return found;
  }
  return null;
}

function findParentId(node: Block, id: string): string | null {
  if (node.children?.some((c) => c.id === id)) return node.id;
  for (const child of node.children ?? []) {
    const found = findParentId(child, id);
    if (found) return found;
  }
  return null;
}