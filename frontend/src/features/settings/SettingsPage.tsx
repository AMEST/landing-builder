import { useEffect, useRef, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api, ApiError } from '../../shared/api';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import type { BackupSummary, SiteSettings } from '../../shared/types';
import { FullPageLoader } from '../../shared/ui/FullPageLoader';
import { MediaPickerModal } from '../media/MediaPickerModal';
import { usePublicSettings, PUBLIC_SETTINGS_KEY } from './useSiteSettings';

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

  const contentInputRef = useRef<HTMLInputElement>(null);
  const mediaInputRef = useRef<HTMLInputElement>(null);
  const [busy, setBusy] = useState<null | 'content' | 'media'>(null);
  const [backupMsg, setBackupMsg] = useState('');
  const [backupErr, setBackupErr] = useState('');

  const importContent = async (file: File) => {
    if (!window.confirm('Восстановление содержимого ЗАМЕНИТ существующие страницы, формы и заявки. Продолжить?')) {
      if (contentInputRef.current) contentInputRef.current.value = '';
      return;
    }
    setBusy('content');
    setBackupMsg('');
    setBackupErr('');
    try {
      const summary = await api.upload<BackupSummary>('/backup/content', file);
      setBackupMsg(`Контент восстановлен: страниц ${summary.pages}, форм ${summary.forms}, заявок ${summary.submissions}`);
      queryClient.invalidateQueries({ queryKey: ['pages'] });
      queryClient.invalidateQueries({ queryKey: ['forms'] });
      queryClient.invalidateQueries({ queryKey: ['submissions'] });
      queryClient.invalidateQueries({ queryKey: ['settings'] });
      queryClient.invalidateQueries({ queryKey: PUBLIC_SETTINGS_KEY });
      void refetchPublic();
    } catch (err) {
      setBackupErr(err instanceof ApiError ? err.message : 'Ошибка восстановления');
    } finally {
      setBusy(null);
      if (contentInputRef.current) contentInputRef.current.value = '';
    }
  };

  const importMedia = async (file: File) => {
    if (!window.confirm('Восстановление медиа ЗАМЕНИТ все файлы в библиотеке. Продолжить?')) {
      if (mediaInputRef.current) mediaInputRef.current.value = '';
      return;
    }
    setBusy('media');
    setBackupMsg('');
    setBackupErr('');
    try {
      const summary = await api.upload<BackupSummary>('/backup/media', file);
      setBackupMsg(`Медиа восстановлено: файлов ${summary.mediaFiles}`);
      queryClient.invalidateQueries({ queryKey: ['media'] });
    } catch (err) {
      setBackupErr(err instanceof ApiError ? err.message : 'Ошибка восстановления');
    } finally {
      setBusy(null);
      if (mediaInputRef.current) mediaInputRef.current.value = '';
    }
  };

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

      <div className="mt-8 border-t pt-6">
        <h3 className="text-lg font-semibold">Резервная копия</h3>
        <p className="mb-3 text-sm text-gray-500">
          Экспорт создаёт полную копию данных сайта. Импорт производит полную замену
          (страницы, формы, заявки, медиа).
        </p>

        <span className="text-sm font-medium">Экспорт</span>
        <div className="mt-2 flex flex-wrap gap-3">
          <a
            href="/api/backup/content"
            className="rounded border px-3 py-1.5 text-sm hover:bg-gray-50"
          >
            Скачать содержимое (.json)
          </a>
          <a
            href="/api/backup/media"
            className="rounded border px-3 py-1.5 text-sm hover:bg-gray-50"
          >
            Скачать медиа (.zip)
          </a>
        </div>

        <span className="mt-4 block text-sm font-medium">Восстановление</span>
        <div className="mt-2 flex flex-wrap items-center gap-3">
          <button
            onClick={() => contentInputRef.current?.click()}
            disabled={busy === 'content'}
            className="rounded border px-3 py-1.5 text-sm hover:bg-gray-50 disabled:opacity-50"
          >
            {busy === 'content' ? 'Импорт контента…' : 'Восстановить содержимое…'}
          </button>
          <input
            ref={contentInputRef}
            type="file"
            accept=".json,application/json"
            className="hidden"
            onChange={(e) => {
              const f = e.target.files?.[0];
              if (f) void importContent(f);
            }}
          />

          <button
            onClick={() => mediaInputRef.current?.click()}
            disabled={busy === 'media'}
            className="rounded border px-3 py-1.5 text-sm hover:bg-gray-50 disabled:opacity-50"
          >
            {busy === 'media' ? 'Импорт медиа…' : 'Восстановить медиа…'}
          </button>
          <input
            ref={mediaInputRef}
            type="file"
            accept=".zip,application/zip"
            className="hidden"
            onChange={(e) => {
              const f = e.target.files?.[0];
              if (f) void importMedia(f);
            }}
          />
        </div>

        {backupMsg && <p className="mt-3 text-sm text-green-600">{backupMsg}</p>}
        {backupErr && <p className="mt-3 text-sm text-red-600">{backupErr}</p>}
      </div>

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