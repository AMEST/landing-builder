import { useEffect } from 'react';
import { usePublicSettings } from '../features/settings/useSiteSettings';

export function usePublicPageTitle(pageTitle?: string | null) {
  const { data: settings } = usePublicSettings();
  const siteTitle = settings?.siteTitle?.trim();

  useEffect(() => {
    const left = pageTitle?.trim();
    const sameAsSite = !!left && !!siteTitle && left.toLowerCase() === siteTitle.toLowerCase();
    document.title = left && siteTitle && !sameAsSite
      ? `${left} - ${siteTitle}`
      : left || siteTitle || 'Лендинг';
  }, [pageTitle, siteTitle]);
}

export function useAdminPageTitle(section = 'Admin') {
  const { data: settings } = usePublicSettings();
  const siteTitle = settings?.siteTitle?.trim();

  useEffect(() => {
    document.title = siteTitle ? `${siteTitle} | ${section}` : section;
  }, [siteTitle, section]);
}