import { useQuery } from '@tanstack/react-query';
import { Navigate } from 'react-router-dom';
import { BlockRenderer } from '../renderer/BlockRenderer';
import { api, ApiError } from '../shared/api';
import type { Page } from '../shared/types';
import { useEffect } from 'react';
import { usePublicSettings } from '../features/settings/useSiteSettings';

export function HomePage() {
  const { data: page, isLoading, error } = useQuery({
    queryKey: ['public-page', 'home'],
    queryFn: () => api.get<Page>('/public/pages/home'),
    retry: false,
  });
  const { data: settings } = usePublicSettings();

  useEffect(() => {
    document.title = page?.seo?.title || page?.title || settings?.siteTitle || 'Лендинг';
  }, [page, settings]);

  if (isLoading) return null;

  if (error instanceof ApiError && error.status === 404) {
    return <Navigate to="/admin" replace />;
  }

  if (!page) return null;

  return <BlockRenderer block={page.root} />;
}