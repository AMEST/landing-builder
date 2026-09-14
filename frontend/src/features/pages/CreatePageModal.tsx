import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useMutation, useQueryClient } from '@tanstack/react-query';
import { api } from '../../shared/api';
import type { PageSummary } from '../../shared/types';

export function CreatePageModal({ onClose }: { onClose: () => void }) {
  const navigate = useNavigate();
  const qc = useQueryClient();
  const [title, setTitle] = useState('');
  const [slug, setSlug] = useState('');

  const mutation = useMutation({
    mutationFn: () => api.post<PageSummary>('/pages', { title, slug }),
    onSuccess: (page) => {
      void qc.invalidateQueries({ queryKey: ['pages'] });
      navigate(`/admin/editor/${page.id}`);
    },
  });

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40" onClick={onClose}>
      <div
        className="w-full max-w-md rounded-lg bg-white p-6 shadow-xl"
        onClick={(e) => e.stopPropagation()}
      >
        <h3 className="mb-4 text-lg font-semibold">Новая страница</h3>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            if (title && mutation.isPending === false) mutation.mutate();
          }}
          className="space-y-4"
        >
          <div>
            <label className="mb-1 block text-sm text-gray-600">Название</label>
            <input
              autoFocus
              value={title}
              onChange={(e) => {
                setTitle(e.target.value);
                if (!slug) setSlug(slugify(e.target.value));
              }}
              className="w-full rounded border px-3 py-2 text-sm"
              placeholder="Мой лендинг"
            />
          </div>
          <div>
            <label className="mb-1 block text-sm text-gray-600">Slug</label>
            <input
              value={slug}
              onChange={(e) => setSlug(slugify(e.target.value))}
              className="w-full rounded border px-3 py-2 font-mono text-sm"
              placeholder="my-landing"
            />
            <p className="mt-1 text-xs text-gray-400">Только [a-z0-9-], 3–64 символа</p>
          </div>
          {mutation.isError && (
            <p className="text-sm text-red-500">Не удалось создать страницу</p>
          )}
          <div className="flex justify-end gap-2 pt-2">
            <button type="button" onClick={onClose} className="rounded border px-4 py-2 text-sm hover:bg-gray-50">
              Отмена
            </button>
            <button
              type="submit"
              disabled={!title || !slug || mutation.isPending}
              className="rounded bg-blue-600 px-4 py-2 text-sm text-white hover:bg-blue-700 disabled:opacity-50"
            >
              {mutation.isPending ? 'Создание...' : 'Создать'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}

function slugify(value: string): string {
  return value
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '');
}