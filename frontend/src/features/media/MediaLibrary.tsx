import { useState, type ChangeEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../../shared/api';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import type { MediaFile } from '../../shared/types';
import { FullPageLoader } from '../../shared/ui/FullPageLoader';
import { useT } from '../../i18n';

function formatSize(bytes: number, t: ReturnType<typeof useT>): string {
  if (bytes < 1024) return `${bytes} ${t('media.size.bytes')}`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} ${t('media.size.kb')}`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} ${t('media.size.mb')}`;
}

export function MediaLibrary() {
  const t = useT();
  useAdminPageTitle(t('media.title'));
  const queryClient = useQueryClient();
  const [error, setError] = useState('');

  const { data: files, isLoading } = useQuery({
    queryKey: ['media'],
    queryFn: () => api.get<MediaFile[]>('/media'),
  });

  const upload = useMutation({
    mutationFn: (file: File) => api.upload<MediaFile>('/media', file),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['media'] }),
    onError: () => setError(t('media.uploadError')),
  });

  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/media/${id}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['media'] }),
    onError: () => setError(t('media.deleteError')),
  });

  const handleFile = (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (file) upload.mutate(file);
    e.target.value = '';
  };

  const copyUrl = async (url: string) => {
    try {
      await navigator.clipboard.writeText(url);
    } catch {
      /* clipboard недоступен */
    }
  };

  if (isLoading) return <FullPageLoader />;

  return (
    <div>
      <div className="mb-4 flex items-center justify-between">
        <h2 className="text-xl font-semibold">{t('media.title')}</h2>
        <label className="cursor-pointer rounded bg-blue-600 px-4 py-2 text-sm text-white hover:bg-blue-700">
          {t('media.upload')}
          <input type="file" className="hidden" onChange={handleFile} />
        </label>
      </div>

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}

      {!files?.length ? (
        <p className="text-sm text-gray-500">{t('media.empty')}</p>
      ) : (
        <div className="grid grid-cols-2 gap-4 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-6">
          {files.map((file) => (
            <div key={file.id} className="overflow-hidden rounded-lg border bg-white">
              <div className="flex h-32 items-center justify-center bg-gray-100">
                {file.contentType.startsWith('image/') ? (
                  <img src={file.url} alt={file.originalName} className="h-full w-full object-cover" />
                ) : (
                  <span className="text-xs text-gray-400">{file.contentType}</span>
                )}
              </div>
              <div className="p-2 text-xs">
                <p className="truncate font-medium" title={file.originalName}>{file.originalName}</p>
                <p className="text-gray-500">{formatSize(file.size, t)}</p>
                <div className="mt-2 flex gap-1">
                  <button
                    onClick={() => copyUrl(file.url)}
                    className="flex-1 rounded bg-gray-100 py-1 hover:bg-gray-200"
                    title={t('media.copyUrl')}
                  >
                    URL
                  </button>
                  <button
                    onClick={() => remove.mutate(file.id)}
                    className="flex-1 rounded bg-red-50 py-1 text-red-600 hover:bg-red-100"
                    title={t('media.delete')}
                  >
                    {t('media.delete')}
                  </button>
                </div>
              </div>
            </div>
          ))}
        </div>
      )}
    </div>
  );
}