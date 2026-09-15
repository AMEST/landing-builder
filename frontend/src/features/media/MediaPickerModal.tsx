import { useState, type ChangeEvent } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../../shared/api';
import type { MediaFile } from '../../shared/types';
import { useT } from '../../i18n';

interface Props {
  onClose: () => void;
  onSelect: (url: string) => void;
}

export function MediaPickerModal({ onClose, onSelect }: Props) {
  const t = useT();
  const queryClient = useQueryClient();
  const [error, setError] = useState('');

  const { data: files } = useQuery({
    queryKey: ['media'],
    queryFn: () => api.get<MediaFile[]>('/media'),
  });

  const upload = useMutation({
    mutationFn: (file: File) => api.upload<MediaFile>('/media', file),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['media'] }),
    onError: () => setError(t('media.uploadError')),
  });

  const handleFile = (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (file) upload.mutate(file);
    e.target.value = '';
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4" onClick={onClose}>
      <div
        className="max-h-[80vh] w-full max-w-2xl overflow-y-auto rounded-lg bg-white p-5"
        onClick={(e) => e.stopPropagation()}
      >
        <div className="mb-4 flex items-center justify-between">
          <h3 className="text-lg font-semibold">{t('mediaPicker.title')}</h3>
          <label className="cursor-pointer rounded bg-blue-600 px-3 py-1.5 text-sm text-white hover:bg-blue-700">
            {t('mediaPicker.upload')}
            <input type="file" className="hidden" onChange={handleFile} />
          </label>
        </div>

        {error && <p className="mb-3 text-sm text-red-600">{error}</p>}

        <div className="grid grid-cols-3 gap-2">
          {files?.map((file) => (
            <button
              key={file.id}
              type="button"
              onClick={() => onSelect(file.url)}
              className="overflow-hidden rounded border bg-gray-100 hover:border-blue-500"
              title={file.originalName}
            >
              {file.contentType.startsWith('image/') ? (
                <img src={file.url} alt={file.originalName} className="h-24 w-full object-cover" />
              ) : (
                <div className="flex h-24 items-center justify-center text-xs text-gray-500">
                  {file.contentType}
                </div>
              )}
            </button>
          ))}
          {!files?.length && <p className="col-span-3 py-6 text-center text-sm text-gray-500">{t('mediaPicker.empty')}</p>}
        </div>
      </div>
    </div>
  );
}