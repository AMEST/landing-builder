import { useEffect } from 'react';
import { useQuery } from '@tanstack/react-query';
import { api } from '../../shared/api';
import type { PublicSiteSettings } from '../../shared/types';

export const PUBLIC_SETTINGS_KEY = ['public-settings'] as const;

export function usePublicSettings() {
  return useQuery({
    queryKey: PUBLIC_SETTINGS_KEY,
    queryFn: () => api.get<PublicSiteSettings>('/public/settings'),
    staleTime: 5 * 60 * 1000,
  });
}

export function SiteSettingsApplier() {
  const { data } = usePublicSettings();

  useEffect(() => {
    if (!data) return;

    if (data.favicon) {
      let link = document.head.querySelector<HTMLLinkElement>('link[rel="icon"]');
      if (!link) {
        link = document.createElement('link');
        link.rel = 'icon';
        document.head.appendChild(link);
      }
      if (link.getAttribute('href') !== data.favicon) link.setAttribute('href', data.favicon);
    }

    if (data.customCss) {
      let style = document.getElementById('site-custom-css') as HTMLStyleElement | null;
      if (!style) {
        style = document.createElement('style');
        style.id = 'site-custom-css';
        document.head.appendChild(style);
      }
      if (style.textContent !== data.customCss) style.textContent = data.customCss;
    }
  }, [data]);

  return null;
}