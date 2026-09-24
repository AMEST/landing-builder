import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { api } from '../../shared/api';
import type { PageSummary } from '../../shared/types';
import { FullPageLoader } from '../../shared/ui/FullPageLoader';
import { CreatePageModal } from './CreatePageModal';
import { ReplacePageModal } from './ReplacePageModal';
import { useT } from '../../i18n';

export function PagesList() {
  const t = useT();
  const [creating, setCreating] = useState(false);
  const [replacing, setReplacing] = useState<PageSummary | null>(null);
  const queryClient = useQueryClient();

  const { data: pages, isLoading } = useQuery({
    queryKey: ['pages'],
    queryFn: () => api.get<PageSummary[]>('/pages'),
  });

  const setHome = useMutation({
    mutationFn: (id: string) => api.put<PageSummary>(`/pages/${id}/home`, {}),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['pages'] }),
  });

  const duplicate = useMutation({
    mutationFn: (id: string) => api.post<PageSummary>(`/pages/${id}/duplicate`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['pages'] }),
  });

  const unpublish = useMutation({
    mutationFn: (id: string) => api.post<PageSummary>(`/pages/${id}/unpublish`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['pages'] }),
  });

  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/pages/${id}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['pages'] }),
  });

  if (isLoading) return <FullPageLoader />;

  return (
    <div>
      <div className="mb-4 flex items-center justify-between">
        <h2 className="text-xl font-semibold">{t('nav.pages')}</h2>
        <button
          onClick={() => setCreating(true)}
          className="rounded bg-blue-600 px-4 py-2 text-sm text-white hover:bg-blue-700"
        >
          {t('pages.create')}
        </button>
      </div>
      <div className="overflow-hidden rounded-lg border">
        <table className="w-full text-left text-sm">
          <thead className="bg-gray-50 text-gray-600">
            <tr>
              <th className="px-4 py-2">{t('pages.colName')}</th>
              <th className="px-4 py-2">Slug</th>
              <th className="px-4 py-2">{t('pages.colDomain')}</th>
              <th className="px-4 py-2">{t('pages.colStatus')}</th>
              <th className="px-4 py-2">{t('pages.colHome')}</th>
              <th className="px-4 py-2">{t('pages.colUpdated')}</th>
              <th className="px-4 py-2">{t('pages.colActions')}</th>
            </tr>
          </thead>
          <tbody className="divide-y">
            {pages?.map((page) => (
              <tr key={page.id} className="hover:bg-gray-50">
                <td className="px-4 py-2 font-medium">
                  <Link to={`/admin/editor/${page.id}`} className="text-blue-600 hover:underline">
                    {page.title}
                  </Link>
                </td>
                <td className="px-4 py-2 font-mono text-gray-500">/{page.slug}</td>
                <td className="px-4 py-2">
                  {page.domain ? (
                    <span className="font-mono text-xs text-gray-600">{page.domain}</span>
                  ) : (
                    <span className="rounded-full bg-gray-100 px-2 py-0.5 text-xs font-medium text-gray-600">
                      {t('pages.defaultZone')}
                    </span>
                  )}
                </td>
                <td className="px-4 py-2">
                  <span className={`rounded-full px-2 py-0.5 text-xs font-medium ${page.status === 'published' ? 'bg-green-100 text-green-700' : 'bg-gray-100 text-gray-600'}`}>
                    {page.status === 'published' ? t('pages.status.published') : t('pages.status.draft')}
                  </span>
                </td>
                <td className="px-4 py-2">
                  {page.isHome ? (
                    <span className="rounded-full bg-amber-100 px-2 py-0.5 text-xs font-medium text-amber-700">
                      {t('pages.homeBadge')}
                    </span>
                  ) : (
                    <button
                      onClick={() => setHome.mutate(page.id)}
                      disabled={setHome.isPending}
                      className="text-xs text-blue-600 hover:underline disabled:opacity-50"
                    >
                      {t('pages.makeHome')}
                    </button>
                  )}
                </td>
                <td className="px-4 py-2 text-gray-500">
                  {new Date(page.updatedAt).toLocaleDateString('ru-RU')}
                </td>
                <td className="px-4 py-2">
                  <div className="flex items-center gap-2 text-xs">
                    <button
                      onClick={() => duplicate.mutate(page.id)}
                      disabled={duplicate.isPending}
                      className="text-gray-600 hover:underline disabled:opacity-50"
                    >
                      {t('pages.duplicate')}
                    </button>
                    <button
                      onClick={() => setReplacing(page)}
                      className="text-orange-600 hover:underline"
                      title={t('pages.replaceTitle')}
                    >
                      {t('pages.replace')}
                    </button>
                    {page.status === 'published' ? (
                      <button
                        onClick={() => unpublish.mutate(page.id)}
                        disabled={unpublish.isPending}
                        className="text-red-600 hover:underline disabled:opacity-50"
                      >
                        {t('pages.unpublish')}
                      </button>
                    ) : (
                      <button
                        onClick={() => {
                          if (window.confirm(t('pages.confirmDelete'))) remove.mutate(page.id);
                        }}
                        disabled={remove.isPending}
                        className="text-red-600 hover:underline disabled:opacity-50"
                      >
                        {t('pages.delete')}
                      </button>
                    )}
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {creating && <CreatePageModal onClose={() => setCreating(false)} />}
      {replacing && (
        <ReplacePageModal
          page={replacing}
          pages={pages ?? []}
          onClose={() => setReplacing(null)}
        />
      )}
    </div>
  );
}