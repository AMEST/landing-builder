import { useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../../shared/api';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import type { SubmissionFormOption, PagedSubmissions, Submission } from '../../shared/types';
import { FullPageLoader } from '../../shared/ui/FullPageLoader';
import { useT } from '../../i18n';

export function SubmissionsTable() {
  const t = useT();
  useAdminPageTitle(t('submissions.title'));
  const [formId, setFormId] = useState<string>('');
  const [status, setStatus] = useState<string>('');
  const [page, setPage] = useState(1);
  const pageSize = 50;

  const { data: forms } = useQuery({
    queryKey: ['submission-form-options'],
    queryFn: () => api.get<SubmissionFormOption[]>('/submissions/form-options'),
  });

  const params = new URLSearchParams({ page: String(page), pageSize: String(pageSize) });
  if (formId) params.set('formId', formId);
  if (status) params.set('status', status);

  const { data: paged, isLoading } = useQuery({
    queryKey: ['submissions', formId, status, page],
    queryFn: () => api.get<PagedSubmissions>(`/submissions?${params}`),
  });

  const selectedForm = formId ? forms?.find((f) => f.id === formId) : null;
  const columns = buildColumns(selectedForm?.fields, paged?.items);

  const totalPages = paged ? Math.max(1, Math.ceil(paged.total / paged.pageSize)) : 1;

  return (
    <div>
      <h2 className="mb-4 text-xl font-semibold">{t('submissions.title')}</h2>
      <div className="mb-4 flex flex-wrap items-end gap-3">
        <div>
          <span className="mb-1 block text-xs text-gray-500">{t('submissions.filterForm')}</span>
          <select
            className="rounded border px-2 py-1 text-sm"
            value={formId}
            onChange={(e) => { setFormId(e.target.value); setPage(1); }}
          >
            <option value="">{t('submissions.all')}</option>
            {forms?.map((f) => <option key={f.id} value={f.id}>{f.name}</option>)}
          </select>
        </div>
        <div>
          <span className="mb-1 block text-xs text-gray-500">{t('submissions.filterStatus')}</span>
          <select
            className="rounded border px-2 py-1 text-sm"
            value={status}
            onChange={(e) => { setStatus(e.target.value); setPage(1); }}
          >
            <option value="">{t('submissions.all')}</option>
            <option value="new">{t('submissions.status.new')}</option>
            <option value="processed">{t('submissions.status.processed')}</option>
            <option value="spam">{t('submissions.status.spam')}</option>
          </select>
        </div>
        <a
          href={`/api/submissions/export.csv?${new URLSearchParams({ ...(formId ? { formId } : {}), ...(status ? { status } : {}) })}`}
          target="_blank"
          rel="noopener noreferrer"
          className="rounded border px-3 py-1 text-sm hover:bg-gray-50"
        >
          {t('submissions.csv')}
        </a>
      </div>

      {isLoading ? <FullPageLoader /> : (
        <div className="overflow-x-auto rounded-lg border">
          <table className="w-full text-left text-sm">
            <thead className="bg-gray-50 text-gray-600">
              <tr>
                <th className="px-3 py-2">{t('submissions.colDate')}</th>
                {columns.map((c) => <th key={c.key} className="px-3 py-2">{c.label}</th>)}
                <th className="px-3 py-2">{t('submissions.colStatus')}</th>
                <th className="px-3 py-2">{t('submissions.colNotes')}</th>
                <th className="px-3 py-2" />
              </tr>
            </thead>
            <tbody className="divide-y">
              {paged?.items.map((sub) => (
                <SubmissionRow key={sub.id} sub={sub} columns={columns} />
              ))}
              {!paged?.items.length && (
                <tr><td colSpan={100} className="px-4 py-8 text-center text-gray-400">{t('submissions.empty')}</td></tr>
              )}
            </tbody>
          </table>
        </div>
      )}

      {paged && paged.total > pageSize && (
        <div className="mt-4 flex items-center justify-center gap-2">
          <button onClick={() => setPage((p) => Math.max(1, p - 1))} disabled={page <= 1} className="rounded border px-3 py-1 text-sm disabled:opacity-40">{t('submissions.prev')}</button>
          <span className="text-sm text-gray-500">{page} / {totalPages}</span>
          <button onClick={() => setPage((p) => Math.min(totalPages, p + 1))} disabled={page >= totalPages} className="rounded border px-3 py-1 text-sm disabled:opacity-40">{t('submissions.next')}</button>
        </div>
      )}
    </div>
  );
}

interface Column {
  key: string;
  label: string;
}

function buildColumns(formFields: SubmissionFormOption['fields'] | undefined, items: Submission[] | undefined): Column[] {
  if (formFields?.length) return formFields.map((f) => ({ key: f.key, label: f.label || f.key }));
  const keys = new Set<string>();
  items?.forEach((s) => Object.keys(s.data).forEach((k) => keys.add(k)));
  return [...keys].map((k) => ({ key: k, label: k }));
}

const STATUS_OPTIONS = ['new', 'processed', 'spam'] as const;

function SubmissionRow({ sub, columns }: { sub: Submission; columns: Column[] }) {
  const t = useT();
  const qc = useQueryClient();
  const remove = useMutation({
    mutationFn: () => api.delete('/submissions/' + sub.id),
    onSuccess: () => void qc.invalidateQueries({ queryKey: ['submissions'] }),
  });
  const mutation = useMutation({
    mutationFn: (patch: { status?: string; notes?: string }) =>
      api.patch(`/submissions/${sub.id}`, patch),
    onSuccess: () => void qc.invalidateQueries({ queryKey: ['submissions'] }),
  });

  return (
    <tr className="hover:bg-gray-50">
      <td className="px-3 py-2 text-xs text-gray-500 whitespace-nowrap">
        {new Date(sub.createdAt).toLocaleString('ru-RU')}
      </td>
      {columns.map((c) => (
        <td key={c.key} className="px-3 py-2 text-sm">
          {String(sub.data[c.key] ?? '')}
        </td>
      ))}
      <td className="px-3 py-2">
        <select
          className="rounded border px-1 py-0.5 text-xs"
          value={sub.status}
          onChange={(e) => mutation.mutate({ status: e.target.value })}
        >
          {STATUS_OPTIONS.map((s) => <option key={s} value={s}>{s}</option>)}
        </select>
      </td>
      <td className="px-3 py-2">
        <input
          className="w-24 rounded border px-1 py-0.5 text-xs"
          defaultValue={sub.notes}
          onBlur={(e) => {
            const v = e.target.value;
            if (v !== sub.notes) mutation.mutate({ notes: v });
          }}
        />
      </td>
      <td className="px-3 py-2 text-xs text-gray-400">
        {mutation.isPending && '...'}
        <button disabled={remove.isPending}
          onClick={() => { if (window.confirm(t('submissions.confirmDelete'))) remove.mutate(); }}
          className="rounded px-2 py-1 text-red-600 disabled:opacity-40">{t('common.delete')}</button>
        {(mutation.error || remove.error) && <span role="alert" className="text-red-600">
          {(mutation.error || remove.error)?.message}
        </span>}
      </td>
    </tr>
  );
}
