import { useEffect, useRef } from 'react';
import { Link, useParams } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { api } from '../shared/api';
import { useAdminPageTitle } from '../shared/usePageTitle';
import type { Page, PageDomainOption } from '../shared/types';
import { FullPageLoader } from '../shared/ui/FullPageLoader';
import { useEditor } from './store';
import { EditorCanvas } from './Canvas';
import { Sidebar } from './Sidebar';
import { Inspector } from './Inspector';
import { useT } from '../i18n';

export function EditorPage() {
  const t = useT();
  const { id } = useParams<{ id: string }>();
  const loadedFor = useRef<string | null>(null);

  const { data: page, isLoading, isError } = useQuery({
    queryKey: ['page', id],
    queryFn: () => api.get<Page>(`/pages/${id}`),
    retry: false,
  });

  useAdminPageTitle(page ? t('editor.title', { title: page.title }) : t('editor.titleShort'));

  useEffect(() => {
    if (page && loadedFor.current !== page.id) {
      loadedFor.current = page.id;
      useEditor.getState().load(page);
    }
  }, [page]);

  if (isLoading) return <FullPageLoader />;
  if (isError || !page) {
    return (
      <div className="p-8 text-center">
        <p className="text-red-500">{t('editor.notFound')}</p>
        <Link to="/admin" className="mt-2 inline-block text-sm text-blue-600 hover:underline">{t('editor.backToList')}</Link>
      </div>
    );
  }

  return <EditorInner />;
}

function EditorInner() {
  const { selectedId, select } = useEditor();

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      const target = e.target as HTMLElement;
      if (target && (target.tagName === 'INPUT' || target.tagName === 'TEXTAREA' || target.isContentEditable)) {
        if (e.key === 'Delete' && selectedId) return;
      }

      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'z') {
        e.preventDefault();
        const { undo, redo } = useEditor.getState();
        if (e.shiftKey) redo();
        else undo();
      } else if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 's') {
        e.preventDefault();
        saveNow();
      } else if (e.key === 'Delete' && selectedId) {
        e.preventDefault();
        useEditor.getState().removeBlock(selectedId);
      } else if (e.key === 'Escape') {
        select(null);
      }
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  }, [selectedId, select]);

  return (
    <div className="flex h-screen flex-col">
      <Toolbar />
      <div className="flex flex-1 overflow-hidden">
        <Sidebar />
        <CanvasHost />
        <Inspector />
      </div>
      <Autosave />
    </div>
  );
}

function CanvasHost() {
  const { tree } = useEditor();
  if (!tree) return <div className="flex-1" />;
  return (
    <div className="flex-1 overflow-y-auto bg-white">
      <EditorCanvas root={tree} />
    </div>
  );
}

function Toolbar() {
  const t = useT();
  const { pageId, title, slug, domain, status, saving, dirty, setMeta, undo, redo } = useEditor();

  const { data: virtualHosts } = useQuery({
    queryKey: ['page-domain-options'],
    queryFn: () => api.get<PageDomainOption[]>('/pages/domain-options'),
    staleTime: 60_000,
  });

  const statusLabel =
    saving === 'saving' ? t('editor.status.saving')
    : saving === 'saved' ? t('editor.status.saved')
    : saving === 'error' ? t('editor.status.error')
    : dirty ? t('editor.status.unsaved')
    : '';

  const publishedUrl = (d: string | null, s: string) => {
    const { protocol, hostname, port } = window.location;
    const host = d ?? hostname;
    const portPart = port ? `:${port}` : '';
    return `${protocol}//${host}${portPart}/${s}`;
  };

  const publish = async () => {
    const s = useEditor.getState();
    if (!s.pageId) return;
    try {
      await api.post<Page>(`/pages/${s.pageId}/publish`, {});
      s.setMeta({ status: 'published' });
      s.markSaved('saved');
    } catch {
      s.markSaved('error');
    }
  };

  return (
    <header className="flex items-center gap-3 border-b bg-white px-4 py-2">
      <Link to="/admin" className="text-sm text-gray-500 hover:text-gray-700">←</Link>
      <input
        className="w-56 rounded border px-2 py-1 text-sm"
        value={title}
        onChange={(e) => setMeta({ title: e.target.value })}
      />
      <input
        className="w-40 rounded border px-2 py-1 font-mono text-sm text-gray-600"
        value={slug}
        onChange={(e) => setMeta({ slug: e.target.value })}
      />
      <select
        className="max-w-[220px] rounded border px-2 py-1 text-sm text-gray-600"
        value={domain ?? ''}
        onChange={(e) => setMeta({ domain: e.target.value || null })}
        title={t('pages.createModal.domainHint')}
      >
        <option value="">{t('pages.createModal.domainDefault')}</option>
        {virtualHosts?.filter((host) => host.domain !== null).map((host) => (
          <option key={host.domain} value={host.domain ?? ''}>
            {host.domain}
          </option>
        ))}
      </select>
      <span className={`rounded-full px-2 py-0.5 text-xs ${status === 'published' ? 'bg-green-100 text-green-700' : 'bg-gray-100 text-gray-600'}`}>
        {status}
      </span>
      <span className="text-xs text-gray-400">{statusLabel}</span>
      <div className="ml-auto flex items-center gap-2">
        <button onClick={undo} className="rounded border px-2 py-1 text-xs hover:bg-gray-50" title={t('editor.undoTitle')}>↩</button>
        <button onClick={redo} className="rounded border px-2 py-1 text-xs hover:bg-gray-50" title={t('editor.redoTitle')}>↪</button>
        <button onClick={saveNow} className="rounded border px-3 py-1 text-xs hover:bg-gray-50">{t('common.save')}</button>
        {status !== 'published' && (
          <a
            href={`/preview/${pageId}`}
            target="_blank"
            rel="noreferrer"
            className="rounded border px-3 py-1 text-xs hover:bg-gray-50"
            title={t('editor.openPreviewTitle')}
          >
            {t('editor.preview')}
          </a>
        )}
        <a
          href={publishedUrl(domain, slug)}
          target="_blank"
          rel="noreferrer"
          className="rounded border px-3 py-1 text-xs hover:bg-gray-50"
          title={t('editor.openPublishedTitle')}
        >
          {t('editor.open')}
        </a>
        {status !== 'published' && (
          <button onClick={publish} className="rounded bg-green-600 px-3 py-1 text-xs text-white hover:bg-green-700">
            {t('editor.publish')}
          </button>
        )}
      </div>
    </header>
  );
}

let saveTimer: ReturnType<typeof setTimeout> | null = null;

async function saveNow() {
  const s = useEditor.getState();
  if (!s.pageId || !s.tree) return;
  s.markSaved('saving');
  try {
    await api.put(`/pages/${s.pageId}`, {
      title: s.title,
      slug: s.slug,
      domain: s.domain,
      status: s.status,
      seo: null,
      root: s.tree,
    });
    s.markSaved('saved');
  } catch {
    s.markSaved('error');
  }
}

// Автосохранение: debounce 1.5 сек по изменениям дерева/меток.
export function Autosave() {
  const { tree, pageId, dirty } = useEditor();
  useEffect(() => {
    if (!tree || !pageId || !dirty) return;
    if (saveTimer) clearTimeout(saveTimer);
    saveTimer = setTimeout(() => { void saveNow(); }, 1500);
    return () => { if (saveTimer) clearTimeout(saveTimer); };
  }, [tree, pageId, dirty]);
  return null;
}
