import { useEffect } from 'react';
import { usePublicSettings } from '../features/settings/useSiteSettings';
import { useI18n } from './index';

export function I18nSync() {
  const { data } = usePublicSettings();

  useEffect(() => {
    if (data?.language) useI18n.getState().setLanguage(data.language);
  }, [data]);

  return null;
}