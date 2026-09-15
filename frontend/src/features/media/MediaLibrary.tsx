import { useState, type ChangeEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../../shared/api';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import type { MediaFile } from '../../shared/types';
import { FullPageLoader } from '../../shared/ui/FullPageLoader';

function formatSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} Б`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} КБ`;
  return `${(bytes / (1024 * 1024)).toFixed(1)} МБ`;
}

export function MediaLibrary() {
  useAdminPageTitle('Медиатека');
  const queryClient = useQueryClient();
  const [error, setError] = useState('');

  const { data: files, isLoading } = useQuery({
    queryKey: ['media'],
    queryFn: () => api.get<MediaFile[]>('/media'),
  });

  const upload = useMutation({
    mutationFn: (file: File) => api.upload<MediaFile>('/media', file),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['media'] }),
    onError: () => setError('Не удалось загрузить файл'),
  });

  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/media/${id}`),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['media'] }),
    onError: () => setError('Не удалось удалить файл'),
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
        <h2 className="text-xl font-semibold">Медиатека</h2>
        <label className="cursor-pointer rounded bg-blue-600 px-4 py-2 text-sm text-white hover:bg-blue-700">
          + Загрузить
          <input type="file" className="hidden" onChange={handleFile} />
        </label>
      </div>

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}

      {!files?.length ? (
        <p className="text-sm text-gray-500">Пока нет файлов. Загрузите первую картинку.</p>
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
                <p className="text-gray-500">{formatSize(file.size)}</p>
                <div className="mt-2 flex gap-1">
                  <button
                    onClick={() => copyUrl(file.url)}
                    className="flex-1 rounded bg-gray-100 py-1 hover:bg-gray-200"
                    title="Скопировать URL"
                  >
                    URL
                  </button>
                  <button
                    onClick={() => remove.mutate(file.id)}
                    className="flex-1 rounded bg-red-50 py-1 text-red-600 hover:bg-red-100"
                    title="Удалить"
                  >
                    Удалить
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