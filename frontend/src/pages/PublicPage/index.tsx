import { useQuery } from '@tanstack/react-query';
import { useParams } from 'react-router-dom';
import { BlockRenderer } from '../../renderer/BlockRenderer';
import { api, ApiError } from '../../shared/api';
import type { Page } from '../../shared/types';
import { useEffect } from 'react';
import { usePublicSettings } from '../../features/settings/useSiteSettings';

export function PublicPage() {
  const { slug = '' } = useParams();

  const { data: page, isLoading, error } = useQuery({
    queryKey: ['public-page', slug],
    queryFn: () => api.get<Page>(`/public/pages/${slug}`),
    retry: false,
  });
  const { data: settings } = usePublicSettings();

  useEffect(() => {
    document.title = page?.seo?.title || page?.title || settings?.siteTitle || 'Лендинг';
  }, [page, settings]);

  if (isLoading) return null;

  if (error instanceof ApiError && error.status === 404) {
    return (
      <div className="flex min-h-screen flex-col items-center justify-center text-center">
        <h1 className="text-3xl font-bold text-gray-800">404</h1>
        <p className="mt-2 text-gray-500">Страница не найдена или не опубликована</p>
        <a href="/admin" className="mt-4 text-sm text-blue-600 hover:underline">Перейти в панель</a>
      </div>
    );
  }

  if (!page) return null;

  return <BlockRenderer block={page.root} />;
}