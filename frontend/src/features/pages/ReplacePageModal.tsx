import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../../shared/api';
import type { PageSummary } from '../../shared/types';

export function ReplacePageModal({
  page, pages, onClose,
}: {
  page: PageSummary;
  pages: PageSummary[];
  onClose: () => void;
}) {
  const queryClient = useQueryClient();
  const [targetId, setTargetId] = useState<string>('');
  const [error, setError] = useState('');

  const replace = useMutation({
    mutationFn: () => api.put<PageSummary>(`/pages/${page.id}/replace`, { targetId }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['pages'] });
      onClose();
    },
    onError: (err: unknown) => setError(err instanceof Error ? err.message : 'Ошибка замены'),
  });

  const targets = pages.filter((p) => p.id !== page.id);

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4" onClick={onClose}>
      <div className="w-full max-w-md rounded-lg bg-white p-5" onClick={(e) => e.stopPropagation()}>
        <h3 className="mb-1 text-lg font-semibold">Заменить страницу</h3>
        <p className="mb-4 text-sm text-gray-500">
          «{page.title}» (/{page.slug}) займёт место выбранной страницы: получит её slug,
          статус и пометку «Главная». Старая страница станет черновиком «(архив)».
        </p>
        <label className="block">
          <span className="text-sm">Какую страницу заменить</span>
          <select
            className="mt-1 w-full rounded border p-2 text-sm"
            value={targetId}
            onChange={(e) => setTargetId(e.target.value)}
          >
            <option value="">Выберите страницу...</option>
            {targets.map((t) => (
              <option key={t.id} value={t.id}>
                {t.title} (/{t.slug}) — {t.status}
              </option>
            ))}
          </select>
        </label>
        {error && <p className="mt-3 text-sm text-red-600">{error}</p>}
        <div className="mt-5 flex justify-end gap-2">
          <button onClick={onClose} className="rounded border px-4 py-2 text-sm hover:bg-gray-50">
            Отмена
          </button>
          <button
            onClick={() => replace.mutate()}
            disabled={!targetId || replace.isPending}
            className="rounded bg-orange-600 px-4 py-2 text-sm text-white hover:bg-orange-700 disabled:opacity-50"
          >
            {replace.isPending ? 'Замена...' : 'Заменить'}
          </button>
        </div>
      </div>
    </div>
  );
}