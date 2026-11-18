import { create } from 'zustand';
import type { Block, Page, SeoData } from '../shared/types';
import type { BlockDefinition } from '../shared/blocks/types';

const clone = <T,>(value: T): T => structuredClone(value);

let counter = 0;
export function genId(): string {
  counter = (counter + 1) % 100000;
  return `blk_${Date.now().toString(36)}_${counter.toString(36)}_${Math.random().toString(36).slice(2, 6)}`;
}

const HISTORY_LIMIT = 100;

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

function updateNodeProps(node: Block, id: string, props: Record<string, unknown>): Block {
  if (node.id === id) return { ...node, props };
  return { ...node, children: node.children?.map((c) => updateNodeProps(c, id, props)) };
}

/** Возвращает новое дерево без узла id (null, если дерево пустое). */
function withoutNode(node: Block | null, id: string): Block | null {
  if (!node) return null;
  if (node.id === id) return null;
  const children = node.children ? node.children.map((c) => withoutNode(c, id)).filter((c): c is Block => c !== null) : undefined;
  return { ...node, children: children?.length ? children : undefined };
}

/** Вставляет блок в children родителя. */
function insertChild(node: Block, parentId: string, block: Block, index: number): Block {
  if (node.id === parentId) {
    const children = [...(node.children ?? [])];
    const safeIndex = Math.max(0, Math.min(index, children.length));
    children.splice(safeIndex, 0, block);
    return { ...node, children };
  }
  return { ...node, children: node.children?.map((c) => insertChild(c, parentId, block, index)) };
}

function swapChildren(node: Block, parentId: string, from: number, to: number): Block {
  if (node.id === parentId) {
    const children = [...(node.children ?? [])];
    if (from < 0 || from >= children.length || to < 0 || to >= children.length) return node;
    const [moved] = children.splice(from, 1);
    children.splice(to, 0, moved);
    return { ...node, children };
  }
  return { ...node, children: node.children?.map((c) => swapChildren(c, parentId, from, to)) };
}

function collectIds(node: Block, ids: Set<string>): void {
  ids.add(node.id);
  node.children?.forEach((c) => collectIds(c, ids));
}

/** true, если узел с id находится внутри поддерева node. */
function containsNode(node: Block, id: string): boolean {
  if (node.id === id) return true;
  return (node.children ?? []).some((c) => containsNode(c, id));
}

export type SaveStatus = 'idle' | 'saving' | 'saved' | 'error';

interface EditorState {
  reset: () => void;
  pageId: string | null;
  tree: Block | null;
  revision: number;
  isHome: boolean;
  seo: SeoData | null;
  loadId: number;
  title: string;
  slug: string;
  domain: string | null;
  status: string;
  selectedId: string | null;
  activeParentId: string | null;
  past: Block[];
  future: Block[];
  dirty: boolean;
  saving: SaveStatus;
  lastError: string;

  load: (page: Page) => void;
  select: (id: string | null) => void;
  updateBlock: (id: string, props: Record<string, unknown>) => void;
  setMeta: (patch: Partial<Pick<EditorState, 'title' | 'slug' | 'status' | 'domain'>>) => void;
  addBlock: (parentId: string, def: BlockDefinition) => void;
  addTemplate: (parentId: string, tree: Block) => void;
  removeBlock: (id: string) => void;
  moveBlock: (id: string, toParentId: string, toIndex: number) => void;
  liftBlock: (id: string) => void;
  moveUp: (id: string) => void;
  moveDown: (id: string) => void;
  swapChildren: (parentId: string, from: number, to: number) => void;
  setActiveParent: (parentId: string | null) => void;
  undo: () => void;
  redo: () => void;
}

function newBlock(def: BlockDefinition): Block {
  return {
    id: genId(),
    type: def.type,
    props: clone(def.defaultProps),
    children: def.isContainer ? [] : undefined,
  };
}

function regenerateIds(node: Block): Block {
  return {
    ...node,
    id: genId(),
    props: clone(node.props),
    children: node.children?.map(regenerateIds),
  };
}

export const useEditor = create<EditorState>((set, get) => {
  const commit = (transform: (tree: Block) => Block, reSelectId: string | null | undefined = undefined) => {
    const { tree, past, saving } = get();
    if (!tree) return;
    const next = transform(clone(tree));
    if (next === tree) return;
    const patch: Partial<EditorState> = {
      tree: next,
      past: [...past.slice(-HISTORY_LIMIT), tree],
      future: [],
      dirty: true,
      saving: saving === 'saving' ? saving : 'idle',
    };
    if (reSelectId !== undefined) patch.selectedId = reSelectId;
    set(patch);
  };

  return {
    reset: () => set({
      pageId: null, tree: null, revision: 0, isHome: false, seo: null, title: '', slug: '', domain: null, status: 'draft',
      selectedId: null, activeParentId: null, past: [], future: [],
      dirty: false, saving: 'idle', lastError: '',
    }),
    pageId: null,
    tree: null,
    revision: 0,
    isHome: false,
    seo: null,
    loadId: 0,
    title: '',
    slug: '',
    domain: null,
    status: 'draft',
    selectedId: null,
    activeParentId: null,
    past: [],
    future: [],
    dirty: false,
    saving: 'idle',
    lastError: '',

    load: (page) => {
      set({
        pageId: page.id,
        loadId: get().loadId + 1,
        revision: page.revision,
        isHome: page.isHome,
        seo: page.seo ?? null,
        tree: clone(page.root),
        title: page.title,
        slug: page.slug,
        domain: page.domain ?? null,
        status: page.status,
        selectedId: null,
        activeParentId: null,
        past: [],
        future: [],
        dirty: false,
        saving: 'idle',
        lastError: '',
      });
    },

    select: (id) => set({ selectedId: id }),

    updateBlock: (id, props) =>
      commit((tree) => updateNodeProps(tree, id, props)),

    setMeta: (patch) => set(state => ({ ...patch, dirty: true, saving: state.saving === 'saving' ? 'saving' : 'idle' })),

    addBlock: (parentId, def) => {
      const block = newBlock(def);
      const selectedId = block.id;
      commit((tree) => insertChild(tree, parentId, block, (findNode(tree, parentId)?.children?.length ?? 0)), selectedId);
    },

    addTemplate: (parentId, tree) => {
      const root = regenerateIds(tree);
      const selectedId = root.id;
      commit((tree) => insertChild(tree, parentId, root, (findNode(tree, parentId)?.children?.length ?? 0)), selectedId);
    },

    removeBlock: (id) => {
      const { selectedId, tree } = get();
      const target = tree ? findNode(tree, id) : null;
      if (!target) return;
      const nextSelected = selectedId === id ? findParentId(tree!, id) ?? null : selectedId;
      const reSelect: string | null | undefined = selectedId === id ? nextSelected : undefined;
      commit((tree) => withoutNode(tree, id)!, reSelect);
    },

    moveBlock: (id, toParentId, toIndex) => {
      const { tree } = get();
      if (!tree || id === toParentId) return;
      const target = findNode(tree, id);
      if (!target) return;
      // Нельзя вложить контейнер в самого себя или в своего потомка.
      if (containsNode(target, toParentId)) return;
      const currentParent = findParentId(tree, id);
      if (!currentParent) return;
      if (currentParent === toParentId) {
        commit((tree) => {
          const parent = findNode(tree, toParentId)!;
          const from = parent.children?.findIndex((c) => c.id === id) ?? -1;
          return from < 0 ? tree : swapChildren(tree, toParentId, from, toIndex);
        });
        return;
      }
      const { past } = get();
      const without = withoutNode(tree, id)!;
      const inserted = insertChild(without, toParentId, target, toIndex);
      set({ tree: inserted, past: [...past.slice(-HISTORY_LIMIT), tree], future: [], dirty: true, saving: 'idle' });
    },

    swapChildren: (parentId, from, to) =>
      commit((tree) => swapChildren(tree, parentId, from, to)),

    liftBlock: (id) => {
      const { tree, past } = get();
      if (!tree) return;
      const target = findNode(tree, id);
      if (!target) return;
      const fromParentId = findParentId(tree, id);
      if (!fromParentId) return;
      const toParentId = findParentId(tree, fromParentId);
      if (!toParentId) return;
      const grandparent = findNode(tree, toParentId)!;
      const index = grandparent.children?.findIndex((c) => c.id === fromParentId) ?? -1;
      if (index < 0) return;

      const without = withoutNode(tree, id)!;
      const inserted = insertChild(without, toParentId, target, index + 1);
      set({ tree: inserted, past: [...past.slice(-HISTORY_LIMIT), tree], future: [], dirty: true, saving: 'idle' });
    },

    moveUp: (id) => {
      const { tree } = get();
      if (!tree) return;
      const parentId = findParentId(tree, id);
      if (!parentId) return;
      const parent = findNode(tree, parentId)!;
      const index = parent.children?.findIndex((c) => c.id === id) ?? -1;
      if (index <= 0) return;
      get().swapChildren(parentId, index, index - 1);
    },

    moveDown: (id) => {
      const { tree } = get();
      if (!tree) return;
      const parentId = findParentId(tree, id);
      if (!parentId) return;
      const parent = findNode(tree, parentId)!;
      const index = parent.children?.findIndex((c) => c.id === id) ?? -1;
      if (index < 0 || index >= (parent.children?.length ?? 0) - 1) return;
      get().swapChildren(parentId, index, index + 1);
    },

    setActiveParent: (parentId) => set({ activeParentId: parentId }),

    undo: () => {
      const { past, future, tree } = get();
      if (past.length === 0 || !tree) return;
      const previous = past[past.length - 1];
      const ids = new Set<string>();
      collectIds(previous, ids);
      set({
        tree: previous,
        past: past.slice(0, -1),
        future: [...future, tree],
        selectedId: get().selectedId && ids.has(get().selectedId!) ? get().selectedId : null,
        dirty: true,
        saving: 'idle',
      });
    },

    redo: () => {
      const { past, future, tree } = get();
      if (future.length === 0 || !tree) return;
      const next = future[future.length - 1];
      set({
        tree: next,
        future: future.slice(0, -1),
        past: [...past, tree],
        dirty: true,
        saving: 'idle',
      });
    },

  };
});
