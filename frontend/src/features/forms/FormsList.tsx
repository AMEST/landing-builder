import { Link } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../../shared/api';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import type { Form } from '../../shared/types';
import { FullPageLoader } from '../../shared/ui/FullPageLoader';
import { useT } from '../../i18n';

export function FormsList() {
  const t = useT();
  const qc = useQueryClient();
  useAdminPageTitle(t('forms.title'));
  const { data: forms, isLoading } = useQuery({
    queryKey: ['forms'],
    queryFn: () => api.get<Form[]>('/forms'),
  });

  const remove = useMutation({
    mutationFn: (id: string) => api.delete(`/forms/${id}`),
    onSuccess: () => void qc.invalidateQueries({ queryKey: ['forms'] }),
  });

  if (isLoading) return <FullPageLoader />;

  return (
    <div>
      <div className="mb-4 flex items-center justify-between">
        <h2 className="text-xl font-semibold">{t('forms.title')}</h2>
        <Link
          to="/admin/forms/new"
          className="rounded bg-blue-600 px-4 py-2 text-sm text-white hover:bg-blue-700"
        >
          {t('forms.create')}
        </Link>
      </div>
      <div className="overflow-hidden rounded-lg border">
        <table className="w-full text-left text-sm">
          <thead className="bg-gray-50 text-gray-600">
            <tr>
              <th className="px-4 py-2">{t('forms.colName')}</th>
              <th className="px-4 py-2">{t('forms.colFields')}</th>
              <th className="px-4 py-2">{t('forms.colCreated')}</th>
              <th className="px-4 py-2" />
            </tr>
          </thead>
          <tbody className="divide-y">
            {forms?.map((form) => (
              <tr key={form.id} className="hover:bg-gray-50">
                <td className="px-4 py-2 font-medium">
                  <Link to={`/admin/forms/${form.id}`} className="text-blue-600 hover:underline">
                    {form.name}
                  </Link>
                </td>
                <td className="px-4 py-2 text-gray-500">{form.fields.length}</td>
                <td className="px-4 py-2 text-gray-500">
                  {new Date(form.createdAt).toLocaleDateString('ru-RU')}
                </td>
                <td className="px-4 py-2 text-right">
                  <button
                    onClick={() => { if (confirm(t('forms.confirmDelete', { name: form.name }))) remove.mutate(form.id); }}
                    className="text-red-500 hover:underline disabled:opacity-50"
                    disabled={remove.isPending}
                  >
                    {t('forms.delete')}
                  </button>
                </td>
              </tr>
            ))}
            {!forms?.length && (
              <tr><td colSpan={4} className="px-4 py-8 text-center text-gray-400">{t('forms.empty')}</td></tr>
            )}
          </tbody>
        </table>
      </div>
    </div>
  );
}