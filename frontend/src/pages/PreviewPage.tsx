import { useQuery } from '@tanstack/react-query';
import { useParams, Link } from 'react-router-dom';
import { BlockRenderer } from '../renderer/BlockRenderer';
import { api, ApiError } from '../shared/api';
import { useAdminPageTitle } from '../shared/usePageTitle';
import type { Page } from '../shared/types';
import { useT } from '../i18n';

export function PreviewPage() {
  const { id = '' } = useParams();
  const t = useT();

  const { data: page, isLoading, error } = useQuery({
    queryKey: ['public-page-preview', id],
    queryFn: () => api.get<Page>(`/public/pages/preview/${id}`),
    retry: false,
  });

  useAdminPageTitle(page ? t('preview.title', { title: page.title }) : t('preview.title'));

  if (isLoading) {
    return (
      <div className="flex min-h-screen items-center justify-center text-sm text-gray-400">
        {t('preview.loading')}
      </div>
    );
  }

  if (error instanceof ApiError) {
    return (
      <div className="flex min-h-screen flex-col items-center justify-center text-center">
        <h1 className="text-3xl font-bold text-gray-800">
          {error.status === 401 ? t('preview.authRequired') : t('preview.notFound')}
        </h1>
        <p className="mt-2 text-gray-500">{error.message}</p>
        <Link to="/admin" className="mt-4 text-sm text-blue-600 hover:underline">
          {t('preview.backToAdmin')}
        </Link>
      </div>
    );
  }

  if (!page) return null;

  return (
    <div className="flex min-h-screen flex-col">
      <div className="flex items-center justify-center gap-3 border-b bg-amber-50 px-4 py-2 text-sm text-amber-700">
        <span>{t('preview.banner', { title: page.title, slug: page.slug })}</span>
        <Link to={`/admin/editor/${page.id}`} className="rounded bg-amber-600 px-3 py-1 text-xs text-white hover:bg-amber-700">
          {t('preview.edit')}
        </Link>
      </div>
      <div className="flex-1">
        <BlockRenderer block={page.root} />
      </div>
    </div>
  );
}