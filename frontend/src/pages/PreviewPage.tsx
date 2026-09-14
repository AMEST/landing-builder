import { useQuery } from '@tanstack/react-query';
import { useParams, Link } from 'react-router-dom';
import { BlockRenderer } from '../renderer/BlockRenderer';
import { api, ApiError } from '../shared/api';
import type { Page } from '../shared/types';
import { useEffect } from 'react';

export function PreviewPage() {
  const { id = '' } = useParams();

  const { data: page, isLoading, error } = useQuery({
    queryKey: ['public-page-preview', id],
    queryFn: () => api.get<Page>(`/public/pages/preview/${id}`),
    retry: false,
  });

  useEffect(() => {
    document.title = page?.seo?.title || page?.title || 'Просмотр';
  }, [page]);

  if (isLoading) {
    return (
      <div className="flex min-h-screen items-center justify-center text-sm text-gray-400">
        Загрузка превью...
      </div>
    );
  }

  if (error instanceof ApiError) {
    return (
      <div className="flex min-h-screen flex-col items-center justify-center text-center">
        <h1 className="text-3xl font-bold text-gray-800">
          {error.status === 401 ? 'Требуется вход' : 'Не найдено'}
        </h1>
        <p className="mt-2 text-gray-500">{error.message}</p>
        <Link to="/admin" className="mt-4 text-sm text-blue-600 hover:underline">
          Вернуться в панель
        </Link>
      </div>
    );
  }

  if (!page) return null;

  return (
    <div className="flex min-h-screen flex-col">
      <div className="flex items-center justify-center gap-3 border-b bg-amber-50 px-4 py-2 text-sm text-amber-700">
        <span>Просмотр черновика: {page.title} (/{page.slug})</span>
        <Link to={`/admin/editor/${page.id}`} className="rounded bg-amber-600 px-3 py-1 text-xs text-white hover:bg-amber-700">
          Редактировать
        </Link>
      </div>
      <div className="flex-1">
        <BlockRenderer block={page.root} />
      </div>
    </div>
  );
}