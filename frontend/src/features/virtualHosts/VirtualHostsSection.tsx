import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api, ApiError } from '../../shared/api';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import type { VirtualHost } from '../../shared/types';
import { FullPageLoader } from '../../shared/ui/FullPageLoader';
import { useT } from '../../i18n';

export function VirtualHostsSection() {
  const t = useT();
  useAdminPageTitle(t('virtualHosts.title'));
  const queryClient = useQueryClient();
  const [domain, setDomain] = useState('');
  const [error, setError] = useState('');

  const { data: hosts, isLoading } = useQuery({
    queryKey: ['virtual-hosts'],
    queryFn: () => api.get<VirtualHost[]>('/virtual-hosts'),
  });

  const add = useMutation({
    mutationFn: (value: string) => api.post<VirtualHost>('/virtual-hosts', { domain: value }),
    onSuccess: () => {
      setDomain('');
      setError('');
      void queryClient.invalidateQueries({ queryKey: ['virtual-hosts'] });
      void queryClient.invalidateQueries({ queryKey: ['pages'] });
    },
    onError: (err: unknown) => setError(err instanceof ApiError ? err.message : t('virtualHosts.addError')),
  });

  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/virtual-hosts/${id}`),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['virtual-hosts'] });
      void queryClient.invalidateQueries({ queryKey: ['pages'] });
    },
    onError: (err: unknown) => setError(err instanceof ApiError ? err.message : t('virtualHosts.deleteError')),
  });

  if (isLoading) return <FullPageLoader />;

  return (
    <div className="max-w-3xl">
      <h2 className="mb-1 text-xl font-semibold">{t('virtualHosts.title')}</h2>
      <p className="mb-4 text-sm text-gray-500">{t('virtualHosts.subtitle')}</p>

      <form
        onSubmit={(e) => {
          e.preventDefault();
          const value = domain.trim();
          if (value && !add.isPending) add.mutate(value);
        }}
        className="mb-6 flex items-start gap-3"
      >
        <div className="flex-1">
          <input
            value={domain}
            onChange={(e) => setDomain(e.target.value.toLowerCase())}
            className="w-full rounded border px-3 py-2 font-mono text-sm"
            placeholder={t('virtualHosts.addPlaceholder')}
          />
          <p className="mt-1 text-xs text-gray-400">{t('virtualHosts.domainHint')}</p>
        </div>
        <button
          type="submit"
          disabled={!domain.trim() || add.isPending}
          className="mt-1 rounded bg-blue-600 px-4 py-2 text-sm text-white hover:bg-blue-700 disabled:opacity-50"
        >
          {add.isPending ? t('virtualHosts.adding') : t('virtualHosts.add')}
        </button>
      </form>

      {error && <p className="mb-4 text-sm text-red-600">{error}</p>}

      {!hosts || hosts.length === 0 ? (
        <p className="text-sm text-gray-500">{t('virtualHosts.empty')}</p>
      ) : (
        <div className="overflow-hidden rounded-lg border">
          <table className="w-full text-left text-sm">
            <thead className="bg-gray-50 text-gray-600">
              <tr>
                <th className="px-4 py-2">{t('virtualHosts.colDomain')}</th>
                <th className="px-4 py-2">{t('virtualHosts.colPages')}</th>
                <th className="px-4 py-2">{t('virtualHosts.colCreated')}</th>
                <th className="px-4 py-2">{t('pages.colActions')}</th>
              </tr>
            </thead>
            <tbody className="divide-y">
              {hosts.map((host) => (
                <tr key={host.id} className="hover:bg-gray-50">
                  <td className="px-4 py-2 font-mono font-medium">{host.domain}</td>
                  <td className="px-4 py-2 text-gray-600">{host.pagesCount}</td>
                  <td className="px-4 py-2 text-gray-500">
                    {new Date(host.createdAt).toLocaleDateString('ru-RU')}
                  </td>
                  <td className="px-4 py-2">
                    <button
                      onClick={() => {
                        if (window.confirm(t('virtualHosts.confirmDelete', { domain: host.domain }))) {
                          remove.mutate(host.id);
                        }
                      }}
                      disabled={remove.isPending}
                      className="text-xs text-red-600 hover:underline disabled:opacity-50"
                    >
                      {t('virtualHosts.delete')}
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}