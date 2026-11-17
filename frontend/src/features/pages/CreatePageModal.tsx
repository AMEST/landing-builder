import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../../shared/api';
import type { PageSummary, PageDomainOption } from '../../shared/types';
import { useT } from '../../i18n';

export function CreatePageModal({ onClose }: { onClose: () => void }) {
  const t = useT();
  const navigate = useNavigate();
  const qc = useQueryClient();
  const [title, setTitle] = useState('');
  const [slug, setSlug] = useState('');
  const [domain, setDomain] = useState('');

  const { data: virtualHosts } = useQuery({
    queryKey: ['page-domain-options'],
    queryFn: () => api.get<PageDomainOption[]>('/pages/domain-options'),
    staleTime: 60_000,
  });

  const mutation = useMutation({
    mutationFn: () => api.post<PageSummary>('/pages', { title, slug, domain: domain || null }),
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
        <h3 className="mb-4 text-lg font-semibold">{t('pages.createModal.title')}</h3>
        <form
          onSubmit={(e) => {
            e.preventDefault();
            if (title && mutation.isPending === false) mutation.mutate();
          }}
          className="space-y-4"
        >
          <div>
            <label className="mb-1 block text-sm text-gray-600">{t('pages.createModal.name')}</label>
            <input
              autoFocus
              value={title}
              onChange={(e) => {
                setTitle(e.target.value);
                if (!slug) setSlug(slugify(e.target.value));
              }}
              className="w-full rounded border px-3 py-2 text-sm"
              placeholder={t('pages.createModal.namePlaceholder')}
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
            <p className="mt-1 text-xs text-gray-400">{t('pages.createModal.slugHint')}</p>
          </div>
          <div>
            <label className="mb-1 block text-sm text-gray-600">{t('pages.createModal.domain')}</label>
            <select
              value={domain}
              onChange={(e) => setDomain(e.target.value)}
              className="w-full rounded border px-3 py-2 text-sm"
            >
              <option value="">{t('pages.createModal.domainDefault')}</option>
              {virtualHosts?.filter((host) => host.domain !== null).map((host) => (
                <option key={host.domain} value={host.domain ?? ''}>
                  {host.domain}
                </option>
              ))}
            </select>
            <p className="mt-1 text-xs text-gray-400">{t('pages.createModal.domainHint')}</p>
          </div>
          {mutation.isError && (
            <p className="text-sm text-red-500">{t('pages.createModal.error')}</p>
          )}
          <div className="flex justify-end gap-2 pt-2">
            <button type="button" onClick={onClose} className="rounded border px-4 py-2 text-sm hover:bg-gray-50">
              {t('common.cancel')}
            </button>
            <button
              type="submit"
              disabled={!title || !slug || mutation.isPending}
              className="rounded bg-blue-600 px-4 py-2 text-sm text-white hover:bg-blue-700 disabled:opacity-50"
            >
              {mutation.isPending ? t('pages.createModal.creating') : t('common.create')}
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
