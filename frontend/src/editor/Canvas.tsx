import { useState } from 'react';
import { DndContext, DragOverlay, PointerSensor, closestCorners, useDroppable, useSensor, useSensors, type DragEndEvent, type DragOverEvent, type DragStartEvent } from '@dnd-kit/core';
import { useSortable } from '@dnd-kit/sortable';
import { CSS } from '@dnd-kit/utilities';
import type { Block } from '../shared/types';
import { getBlockDefinition } from '../shared/blocks/registry';
import { useEditor } from './store';
import { useT, blockLabel } from '../i18n';

const DROP_PREFIX = 'drop:';
const DROP_TOP = 'drop:top:';
const DROP_BOTTOM = 'drop:bottom:';

export function EditorCanvas({ root }: { root: Block }) {
  const { setActiveParent } = useEditor();
  const [overlay, setOverlay] = useState<Block | null>(null);

  const sensors = useSensors(useSensor(PointerSensor, { activationConstraint: { distance: 6 } }));

  const handleDragStart = (e: DragStartEvent) => {
    const block = findNode(root, String(e.active.id));
    if (!block) return;
    setOverlay(block);
    setActiveParent(findParentId(root, block.id) ?? root.id);
  };

  const handleDragOver = (e: DragOverEvent) => {
    const { over } = e;
    if (!over) return;
    const overId = String(over.id);
    if (overId.startsWith(DROP_TOP)) {
      setActiveParent(overId.slice(DROP_TOP.length));
      return;
    }
    if (overId.startsWith(DROP_BOTTOM)) {
      setActiveParent(overId.slice(DROP_BOTTOM.length));
      return;
    }
    if (overId.startsWith(DROP_PREFIX)) {
      setActiveParent(overId.slice(DROP_PREFIX.length));
      return;
    }
    const overParent = findParentId(root, overId);
    if (overParent) setActiveParent(overParent);
  };

  const handleDragEnd = (e: DragEndEvent) => {
    const { active, over } = e;
    setOverlay(null);
    setActiveParent(null);
    if (!over) return;

    const { moveBlock, swapChildren, select: selectAction, activeParentId } = useEditor.getState();
    const activeId = String(active.id);
    const overId = String(over.id);
    if (activeId === overId) return;

    if (overId.startsWith(DROP_TOP)) {
      const toParentId = overId.slice(DROP_TOP.length);
      moveBlock(activeId, toParentId, 0);
      return;
    }

    if (overId.startsWith(DROP_BOTTOM)) {
      const toParentId = overId.slice(DROP_BOTTOM.length);
      moveBlock(activeId, toParentId, findNode(root, toParentId)?.children?.length ?? 0);
      return;
    }

    if (overId.startsWith(DROP_PREFIX)) {
      const toParentId = overId.slice(DROP_PREFIX.length);
      if (toParentId !== activeParentId) {
        moveBlock(activeId, toParentId, findNode(root, toParentId)?.children?.length ?? 0);
      }
      return;
    }

    const activeParent = findParentId(root, activeId);
    const overParent = findParentId(root, overId);
    if (!activeParent || !overParent) return;

    if (activeParent === overParent) {
      const parent = findNode(root, activeParent)!;
      const from = parent.children?.findIndex((c) => c.id === activeId) ?? -1;
      const to = parent.children?.findIndex((c) => c.id === overId) ?? -1;
      if (from >= 0 && to >= 0) swapChildren(activeParent, from, to);
    } else {
      const overParentNode = findNode(root, overParent)!;
      const overIndex = Math.max(0, overParentNode.children?.findIndex((c) => c.id === overId) ?? 0);
      moveBlock(activeId, overParent, overIndex);
    }

    selectAction(activeId);
  };

  return (
    <DndContext
      sensors={sensors}
      collisionDetection={closestCorners}
      onDragStart={handleDragStart}
      onDragOver={handleDragOver}
      onDragEnd={handleDragEnd}
      onDragCancel={() => { setOverlay(null); setActiveParent(null); }}
    >
      <div className="min-h-full p-6">
        <NodeEditor block={root} depth={0} />
      </div>
      <DragOverlay>
        {overlay ? <SortablePreview block={overlay} /> : null}
      </DragOverlay>
    </DndContext>
  );
}

function NodeEditor({ block, depth }: { block: Block; depth: number }) {
  const isRoot = depth === 0;
  const def = getBlockDefinition(block.type);
  const isContainerBlock = def?.isContainer ?? false;

  if (isRoot) {
    return <ContainerBody block={block} depth={depth} />;
  }

  const sortable = useSortable({ id: block.id });
  const style = {
    transform: CSS.Translate.toString(sortable.transform),
    transition: sortable.transition,
    opacity: sortable.isDragging ? 0.35 : 1,
  };

  return (
    <div ref={sortable.setNodeRef} style={style} {...sortable.attributes} className="my-2">
      <BlockFrame
        block={block}
        isContainerBlock={isContainerBlock}
        dragRef={sortable.setActivatorNodeRef}
        dragListeners={sortable.listeners}
        canLift={depth >= 2}
      >
        {isContainerBlock ? <ContainerBody block={block} depth={depth} /> : <LeafPreview block={block} />}
      </BlockFrame>
    </div>
  );
}

function ContainerBody({ block, depth }: { block: Block; depth: number }) {
  const t = useT();
  const { selectedId, select } = useEditor();
  const { setNodeRef, isOver } = useDroppable({ id: `${DROP_PREFIX}${block.id}` });
  const { setNodeRef: setTopRef, isOver: isTopOver } = useDroppable({ id: `${DROP_TOP}${block.id}` });
  const { setNodeRef: setBottomRef, isOver: isBottomOver } = useDroppable({ id: `${DROP_BOTTOM}${block.id}` });
  const childrenIds = block.children?.map((c) => c.id) ?? [];

  return (
    <div
      ref={setNodeRef}
      onClick={(e) => { e.stopPropagation(); select(block.id); }}
      className={`rounded-md border-2 p-2 ${isOver || isTopOver ? 'border-blue-400 bg-blue-50/40' : block.id === selectedId ? 'border-blue-500' : 'border-gray-300'} bg-gray-50/60`}
    >
      <div
        ref={setTopRef}
        onClick={(e) => e.stopPropagation()}
        className={`mb-1 -mt-1 flex h-3 items-center justify-center rounded border border-dashed text-[10px] leading-none transition-colors ${isTopOver ? 'border-blue-500 bg-blue-100 text-blue-600' : 'border-transparent text-transparent hover:border-gray-400 hover:text-gray-400'}`}
      >
        {t('canvas.toTop')}
      </div>
      <div className="mb-1 flex items-center justify-between text-[11px] text-gray-400">
        <span className="font-mono font-semibold uppercase">{block.type}</span>
        <span className="text-gray-300">{childrenIds.length ? t('canvas.blockCount', { count: childrenIds.length }) : t('canvas.empty')}</span>
      </div>
      {block.children?.map((child) => (
        <NodeEditor key={child.id} block={child} depth={depth + 1} />
      ))}
      {!childrenIds.length && (
        <div className="rounded border-2 border-dashed border-gray-300 py-6 text-center text-xs text-gray-400">
          {t('canvas.dropHint')}
        </div>
      )}
      <div
        ref={setBottomRef}
        onClick={(e) => e.stopPropagation()}
        className={`mt-1 flex h-3 items-center justify-center rounded border border-dashed text-[10px] leading-none transition-colors ${isBottomOver ? 'border-blue-500 bg-blue-100 text-blue-600' : 'border-transparent text-transparent hover:border-gray-400 hover:text-gray-400'}`}
      >
        {t('canvas.toBottom')}
      </div>
    </div>
  );
}

function BlockFrame({
  block, isContainerBlock, dragRef, dragListeners, children, canLift,
}: {
  block: Block;
  isContainerBlock: boolean;
  dragRef?: (node: HTMLElement | null) => void;
  dragListeners?: Record<string, unknown>;
  children: React.ReactNode;
  canLift?: boolean;
}) {
  const { selectedId, select, removeBlock, liftBlock, moveUp, moveDown } = useEditor();
  const t = useT();
  const selected = block.id === selectedId;

  return (
    <div
      onClick={(e) => { e.stopPropagation(); select(block.id); }}
      className={`group relative cursor-pointer rounded-md border ${selected ? 'border-blue-500 ring-1 ring-blue-200' : 'border-transparent hover:border-gray-300'}`}
    >
      <div
        {...(dragListeners ?? {})}
        ref={dragRef}
        onClick={(e) => e.stopPropagation()}
        className={`absolute -top-2.5 right-1 z-10 flex cursor-grab items-center gap-1 rounded border bg-white px-1.5 py-0.5 text-[10px] text-gray-600 shadow-sm ${selected ? 'visible' : 'invisible group-hover:visible'}`}
      >
        <span className="font-semibold">{block.type}</span>
        {isContainerBlock && <span className="text-gray-300">{t('canvas.container')}</span>}
        {canLift && (
          <button
            title={t('canvas.liftTooltip')}
            onClick={(e) => { e.stopPropagation(); liftBlock(block.id); }}
            onPointerDown={(e) => e.stopPropagation()}
            className="px-1 text-gray-500 hover:bg-gray-100"
          >
            ⇧
          </button>
        )}
        <span className="text-gray-300">|</span>
        <button
          title={t('canvas.moveUpTooltip')}
          onClick={(e) => { e.stopPropagation(); moveUp(block.id); }}
          onPointerDown={(e) => e.stopPropagation()}
          className="px-1 text-gray-500 hover:bg-gray-100"
        >
          ↑
        </button>
        <button
          title={t('canvas.moveDownTooltip')}
          onClick={(e) => { e.stopPropagation(); moveDown(block.id); }}
          onPointerDown={(e) => e.stopPropagation()}
          className="px-1 text-gray-500 hover:bg-gray-100"
        >
          ↓
        </button>
        <button
          title={t('canvas.deleteTooltip')}
          onClick={() => removeBlock(block.id)}
          onPointerDown={(e) => e.stopPropagation()}
          className="ml-1 px-1 text-red-500 hover:bg-red-50"
        >
          🗑
        </button>
      </div>
      <div>{children}</div>
    </div>
  );
}

function LeafPreview({ block }: { block: Block }) {
  const t = useT();
  const def = getBlockDefinition(block.type);
  const Renderer = def?.render;
  if (!Renderer) return <div className="text-xs text-red-400">{t('canvas.unknownBlock', { type: block.type })}</div>;
  return (
    <div className="pointer-events-none cursor-pointer">
      <Renderer props={block.props} editing />
    </div>
  );
}

function SortablePreview({ block }: { block: Block }) {
  const t = useT();
  const def = getBlockDefinition(block.type);
  return (
    <div className="rounded-md border border-blue-400 bg-white/90 p-2 shadow-lg">
      <div className="text-[11px] font-mono font-semibold uppercase text-blue-600">{block.type}</div>
      <div className="text-xs text-gray-500">{def ? blockLabel(t, def.type, def.label) : t('canvas.unknownBlock', { type: block.type })}</div>
    </div>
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

function findParentId(node: Block, id: string): string | null {
  if (node.children?.some((c) => c.id === id)) return node.id;
  for (const child of node.children ?? []) {
    const found = findParentId(child, id);
    if (found) return found;
  }
  return null;
}