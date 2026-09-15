import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api, ApiError } from '../../shared/api';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import type { SiteSettings } from '../../shared/types';
import { FullPageLoader } from '../../shared/ui/FullPageLoader';
import { MediaPickerModal } from '../media/MediaPickerModal';
import { usePublicSettings } from './useSiteSettings';

export function SettingsPage() {
  useAdminPageTitle('Настройки');
  const { data, isLoading } = useQuery({
    queryKey: ['settings'],
    queryFn: () => api.get<SiteSettings>('/settings'),
  });
  const { refetch: refetchPublic } = usePublicSettings();
  const queryClient = useQueryClient();

  const [form, setForm] = useState<SiteSettings>({});
  useEffect(() => {
    if (data) setForm(data);
  }, [data]);
  const [error, setError] = useState('');
  const [pickerTarget, setPickerTarget] = useState<'favicon' | 'ogImage' | null>(null);

  const save = useMutation({
    mutationFn: () => api.put<SiteSettings>('/settings', form),
    onSuccess: (saved) => {
      setError('');
      setForm(saved);
      queryClient.setQueryData(['settings'], saved);
      refetchPublic();
    },
    onError: (err: unknown) => setError(err instanceof ApiError ? err.message : 'Ошибка сохранения'),
  });

  if (isLoading) return <FullPageLoader />;

  const pick = (target: 'favicon' | 'ogImage', url: string) => {
    setForm((f) => ({ ...f, [target]: url }));
    setPickerTarget(null);
  };

  return (
    <div className="max-w-2xl">
      <h2 className="mb-1 text-xl font-semibold">Настройки сайта</h2>
      <p className="mb-4 text-sm text-gray-500">
        Изменения в title, description и og:image попадают в выдаваемый index.html в течение ~5 минут
        (серверный кеш). Остальные настройки применяются сразу.
      </p>

      <label className="mb-4 block">
        <span className="text-sm">Название сайта</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={form.siteTitle ?? ''}
          onChange={(e) => setForm({ ...form, siteTitle: e.target.value })}
          placeholder="Лендинг-конструктор"
        />
      </label>

      <div className="mb-4">
        <span className="text-sm">Favicon</span>
        <div className="mt-1 flex items-center gap-3">
          {form.favicon && (
            <img src={form.favicon} alt="" className="h-8 w-8 rounded border object-contain" />
          )}
          <button
            onClick={() => setPickerTarget('favicon')}
            className="rounded border px-3 py-1.5 text-sm hover:bg-gray-50"
          >
            {form.favicon ? 'Заменить' : 'Выбрать'}
          </button>
          {form.favicon && (
            <button
              onClick={() => setForm({ ...form, favicon: null })}
              className="text-sm text-red-600 hover:underline"
            >
              Убрать
            </button>
          )}
        </div>
      </div>

      <label className="mb-4 block">
        <span className="text-sm">Мета-описание (description)</span>
        <textarea
          className="mt-1 w-full rounded border p-2 text-sm"
          rows={2}
          value={form.metaDescription ?? ''}
          onChange={(e) => setForm({ ...form, metaDescription: e.target.value })}
          placeholder="Краткое описание сайта для поисковиков"
        />
      </label>

      <div className="mb-4">
        <span className="text-sm">Картинка для соцсетей (og:image)</span>
        <div className="mt-1 flex items-center gap-3">
          {form.ogImage && (
            <img src={form.ogImage} alt="" className="h-12 w-20 rounded border object-cover" />
          )}
          <button
            onClick={() => setPickerTarget('ogImage')}
            className="rounded border px-3 py-1.5 text-sm hover:bg-gray-50"
          >
            {form.ogImage ? 'Заменить' : 'Выбрать'}
          </button>
          {form.ogImage && (
            <button
              onClick={() => setForm({ ...form, ogImage: null })}
              className="text-sm text-red-600 hover:underline"
            >
              Убрать
            </button>
          )}
        </div>
      </div>

      <label className="block">
        <span className="text-sm">Глобальный CSS</span>
        <textarea
          className="mt-1 w-full rounded border p-2 font-mono text-xs"
          rows={8}
          value={form.customCss ?? ''}
          onChange={(e) => setForm({ ...form, customCss: e.target.value })}
          placeholder="Например: body { font-family: sans-serif; }"
        />
      </label>

      {error && <p className="mt-3 text-sm text-red-600">{error}</p>}

      <div className="mt-5">
        <button
          onClick={() => save.mutate()}
          disabled={save.isPending}
          className="rounded bg-blue-600 px-5 py-2 text-sm text-white hover:bg-blue-700 disabled:opacity-50"
        >
          {save.isPending ? 'Сохранение...' : 'Сохранить'}
        </button>
      </div>

      {pickerTarget && (
        <MediaPickerModal
          onClose={() => setPickerTarget(null)}
          onSelect={(url) => pick(pickerTarget, url)}
        />
      )}
    </div>
  );
}