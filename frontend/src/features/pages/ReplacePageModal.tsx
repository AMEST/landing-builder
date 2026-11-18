import { useState } from 'react';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api, ApiError } from '../../shared/api';
import type { PageSummary } from '../../shared/types';
import { useT } from '../../i18n';

export function ReplacePageModal({
  page, pages, onClose,
}: {
  page: PageSummary;
  pages: PageSummary[];
  onClose: () => void;
}) {
  const t = useT();
  const queryClient = useQueryClient();
  const [targetId, setTargetId] = useState<string>('');
  const [targetRevision, setTargetRevision] = useState(0);
  const [error, setError] = useState('');

  const replace = useMutation({
    mutationFn: () => api.put<PageSummary>(`/pages/${page.id}/replace`, { targetId, expectedRevision: page.revision, targetExpectedRevision: targetRevision }),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['pages'] });
      onClose();
    },
    onError: (err: unknown) => {
      setError(err instanceof Error ? err.message : t('pages.replaceModal.error'));
      if (err instanceof ApiError && err.code === 'version_conflict') void queryClient.invalidateQueries({ queryKey: ['pages'] });
    },
  });

  const targets = pages.filter((p) => p.id !== page.id);

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4" onClick={onClose}>
      <div className="w-full max-w-md rounded-lg bg-white p-5" onClick={(e) => e.stopPropagation()}>
        <h3 className="mb-1 text-lg font-semibold">{t('pages.replaceModal.title')}</h3>
        <p className="mb-4 text-sm text-gray-500">
          {t('pages.replaceModal.description', { title: page.title, slug: page.slug })}
        </p>
        <label className="block">
          <span className="text-sm">{t('pages.replaceModal.targetLabel')}</span>
          <select
            className="mt-1 w-full rounded border p-2 text-sm"
            value={targetId}
            onChange={(e) => {
            setTargetId(e.target.value);
            setTargetRevision(targets.find(target => target.id === e.target.value)?.revision ?? 0);
          }}
          >
            <option value="">{t('pages.replaceModal.selectTarget')}</option>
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
            {t('common.cancel')}
          </button>
          <button
            onClick={() => replace.mutate()}
            disabled={!targetId || replace.isPending}
            className="rounded bg-orange-600 px-4 py-2 text-sm text-white hover:bg-orange-700 disabled:opacity-50"
          >
            {replace.isPending ? t('pages.replaceModal.replacing') : t('pages.replace')}
          </button>
        </div>
      </div>
    </div>
  );
}