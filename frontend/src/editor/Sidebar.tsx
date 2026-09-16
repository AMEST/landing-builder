import { useState } from 'react';
import type { Block } from '../shared/types';
import type { BlockDefinition } from '../shared/blocks/types';
import { getBlockDefinition, registry } from '../shared/blocks/registry';
import { useEditor } from './store';
import { useT, blockLabel } from '../i18n';
import type { TKey } from '../i18n';
import { templates, templateCategories, resolveTemplateTree } from './templates';

type Tab = 'blocks' | 'templates';

export function Sidebar() {
  const t = useT();
  const [tab, setTab] = useState<Tab>('blocks');
  const items = Object.values(registry).sort((a, b) =>
    blockLabel(t, a.type, a.label).localeCompare(blockLabel(t, b.type, b.label)),
  );

  const add = (type: string) => {
    const state = useEditor.getState();
    const def = registry[type];
    if (!def || !state.tree) return;
    const parentId = parentForAdd(state.tree, state.selectedId);
    state.addBlock(parentId, def);
  };

  const addTemplate = (tree: Block) => {
    const state = useEditor.getState();
    if (!state.tree) return;
    const parentId = parentForAdd(state.tree, state.selectedId);
    state.addTemplate(parentId, resolveTemplateTree(tree, t));
  };

  return (
    <aside className="w-64 shrink-0 overflow-y-auto border-r bg-gray-50 p-3">
      <div className="mb-3 flex rounded border border-gray-200 bg-white p-0.5">
        {(['blocks', 'templates'] as Tab[]).map((id) => (
          <button
            key={id}
            onClick={() => setTab(id)}
            className={`flex-1 rounded px-2 py-1.5 text-sm font-medium transition-colors ${
              tab === id ? 'bg-blue-100 text-blue-700' : 'text-gray-500 hover:text-gray-700'
            }`}
          >
            {t(id === 'blocks' ? 'sidebar.tab.blocks' : 'sidebar.tab.templates')}
          </button>
        ))}
      </div>

      {tab === 'blocks' ? (
        <BlocksPanel items={items} t={t} add={add} />
      ) : (
        <TemplatesPanel t={t} addTemplate={addTemplate} />
      )}
    </aside>
  );
}

function BlocksPanel({
  items,
  t,
  add,
}: {
  items: BlockDefinition[];
  t: ReturnType<typeof useT>;
  add: (type: string) => void;
}) {
  return (
    <>
      <h3 className="mb-2 text-sm font-semibold text-gray-600">{t('sidebar.title')}</h3>
      <p className="mb-2 text-xs text-gray-400">{t('sidebar.hint')}</p>
      <div className="space-y-1">
        {items.map((def) => (
          <button
            key={def.type}
            onClick={() => add(def.type)}
            className="w-full rounded border border-gray-200 bg-white px-3 py-2 text-left text-sm hover:border-blue-400 hover:bg-blue-50"
          >
            <span className="font-medium">{blockLabel(t, def.type, def.label)}</span>
            {def.isContainer && <span className="ml-1 text-xs text-gray-400">{t('sidebar.container')}</span>}
          </button>
        ))}
      </div>
    </>
  );
}

function TemplatesPanel({
  t,
  addTemplate,
}: {
  t: ReturnType<typeof useT>;
  addTemplate: (tree: Block) => void;
}) {
  return (
    <>
      <div className="mb-3">
        <h3 className="mb-1 text-sm font-semibold text-gray-600">{t('templates.title')}</h3>
        <p className="text-xs text-gray-400">{t('templates.hint')}</p>
      </div>
      <div className="space-y-4">
        {templateCategories.map((cat) => {
          const catTemplates = templates.filter((tpl) => tpl.category === cat.id);
          if (catTemplates.length === 0) return null;
          return (
            <div key={cat.id}>
              <h4 className="mb-2 text-xs font-semibold uppercase tracking-wide text-gray-500">
                {t(cat.nameKey as TKey)}
              </h4>
              <div className="space-y-2">
                {catTemplates.map((tpl) => (
                  <button
                    key={tpl.id}
                    onClick={() => addTemplate(tpl.tree)}
                    className="block w-full rounded border border-gray-200 bg-white px-3 py-3 text-left text-sm shadow-sm transition-colors hover:border-blue-400 hover:bg-blue-50"
                  >
                    <span className="block font-medium text-gray-800">{t(tpl.nameKey as TKey)}</span>
                    <span className="mt-1 block text-xs text-gray-500">{t(tpl.descriptionKey as TKey)}</span>
                  </button>
                ))}
              </div>
            </div>
          );
        })}
      </div>
    </>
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