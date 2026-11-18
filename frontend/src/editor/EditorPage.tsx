import { useEffect, useRef } from 'react';
import { Link, useParams } from 'react-router-dom';
import { useQuery } from '@tanstack/react-query';
import { api, ApiError } from '../shared/api';
import { useAdminPageTitle } from '../shared/usePageTitle';
import type { Page, PageDomainOption, PageSummary } from '../shared/types';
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

  const { data: page, isLoading, isError, refetch } = useQuery({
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

  return <EditorInner reload={async () => {
    if (!window.confirm(t('editor.confirmReload'))) return;
    const result = await refetch();
    if (!result.isError && result.data) useEditor.getState().load(result.data);
  }} />;
}

function EditorInner({ reload }: { reload: () => Promise<void> }) {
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
      <Toolbar reload={reload} />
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

function Toolbar({ reload }: { reload: () => Promise<void> }) {
  const t = useT();
  const { pageId, title, slug, domain, status, saving, dirty, isHome, lastError, setMeta, undo, redo } = useEditor();

  const { data: virtualHosts } = useQuery({
    queryKey: ['page-domain-options'],
    queryFn: () => api.get<PageDomainOption[]>('/pages/domain-options'),
    staleTime: 60_000,
  });

  const statusLabel =
    lastError === 'version_conflict' ? t('editor.versionConflict')
    : saving === 'saving' ? t('editor.status.saving')
    : saving === 'saved' ? t('editor.status.saved')
    : saving === 'error' ? t('editor.status.error')
    : dirty ? t('editor.status.unsaved')
    : '';

  const publishedUrl = (d: string | null, s: string) => {
    const { protocol, hostname, port } = window.location;
    const host = d ?? hostname;
    const portPart = port ? `:${port}` : '';
    return `${protocol}//${host}${portPart}/${isHome ? '' : s}`;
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
      <span role="status" className="text-xs text-gray-500">{statusLabel}</span>
      {lastError === 'version_conflict' && <button onClick={() => void reload()}
        className="rounded border px-2 py-1 text-xs">{t('editor.reload')}</button>}
      <div className="ml-auto flex items-center gap-2">
        <button onClick={undo} className="rounded border px-2 py-1 text-xs hover:bg-gray-50" title={t('editor.undoTitle')}>↩</button>
        <button onClick={redo} className="rounded border px-2 py-1 text-xs hover:bg-gray-50" title={t('editor.redoTitle')}>↪</button>
        <button onClick={() => void saveNow()} disabled={saving === 'saving' || lastError === 'version_conflict'} className="rounded border px-3 py-1 text-xs hover:bg-gray-50">{t('common.save')}</button>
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
          <button onClick={() => void saveNow(true)} disabled={saving === 'saving' || lastError === 'version_conflict'} className="rounded bg-green-600 px-3 py-1 text-xs text-white hover:bg-green-700">
            {t('editor.publish')}
          </button>
        )}
      </div>
    </header>
  );
}

const writes = new Set<string>();

async function saveNow(publish = false) {
  const snapshot = useEditor.getState();
  const { pageId, tree, loadId } = snapshot;
  if (!pageId || !tree || writes.has(pageId) || snapshot.lastError === 'version_conflict') return;
  if (!publish && !snapshot.dirty) return;

  writes.add(pageId);
  useEditor.setState({ saving: 'saving', lastError: '' });
  const isCurrent = () => {
    const current = useEditor.getState();
    return current.pageId === pageId && current.loadId === loadId;
  };

  try {
    let revision = snapshot.revision;
    if (snapshot.dirty) {
      const result = await api.put<PageSummary>(`/pages/${pageId}`, {
        title: snapshot.title,
        slug: snapshot.slug,
        domain: snapshot.domain,
        status: snapshot.status,
        seo: snapshot.seo,
        root: tree,
        expectedRevision: revision,
      });
      revision = result.revision;
      if (!isCurrent()) return;

      const current = useEditor.getState();
      const editedDuringSave = current.tree !== tree || current.title !== snapshot.title
        || current.slug !== snapshot.slug || current.domain !== snapshot.domain;
      useEditor.setState({ revision, dirty: editedDuringSave, saving: publish ? 'saving' : 'saved' });
    }

    if (publish && isCurrent() && !useEditor.getState().dirty) {
      const result = await api.post<PageSummary>(`/pages/${pageId}/publish?expectedRevision=${revision}`);
      if (isCurrent()) useEditor.setState({ revision: result.revision, status: result.status });
    }
    if (isCurrent()) useEditor.setState({ saving: 'saved' });
  } catch (error) {
    if (isCurrent()) useEditor.setState({ saving: 'error', lastError: error instanceof ApiError ? error.code ?? '' : '' });
  } finally {
    writes.delete(pageId);
  }
}

export function Autosave() {
  const { tree, pageId, title, slug, domain, dirty, saving, lastError } = useEditor();
  useEffect(() => {
    if (!tree || !pageId || !dirty || saving === 'saving' || saving === 'error'
      || lastError === 'version_conflict') return;
    const timer = setTimeout(() => { void saveNow(); }, 1500);
    return () => clearTimeout(timer);
  }, [tree, pageId, title, slug, domain, dirty, saving, lastError]);
  return null;
}
