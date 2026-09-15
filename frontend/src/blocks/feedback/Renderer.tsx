import { useState, type FormEvent } from 'react';
import { useMutation, useQuery } from '@tanstack/react-query';
import type { BlockRenderProps } from '../../shared/blocks/types';
import { api } from '../../shared/api';
import type { FormField, PublicForm } from '../../shared/types';
import { useT } from '../../i18n';

type Status = 'idle' | 'submitting' | 'success' | 'error';

export const HONEYPOT_FIELD = 'website';

export function FeedbackRenderer({ props }: BlockRenderProps) {
  const t = useT();
  const formId = (props.formId as string | null) ?? null;
  const title = String(props.title ?? t('feedbackRenderer.defaultTitle'));
  const layout = String(props.layout ?? 'stack');

  const [openedAt] = useState(() => Date.now());
  const [status, setStatus] = useState<Status>('idle');
  const [error, setError] = useState('');
  const [values, setValues] = useState<Record<string, string>>({});
  const [checked, setChecked] = useState<Record<string, boolean>>({});
  const [honeypot, setHoneypot] = useState('');

  const { data: form, isLoading } = useQuery({
    queryKey: ['public-form', formId],
    queryFn: () => (formId ? api.get<PublicForm>(`/public/forms/${formId}`) : Promise.resolve(null)),
    enabled: formId !== null,
    retry: false,
  });

  const submitMutation = useMutation({
    mutationFn: () => {
      const payload: Record<string, unknown> = {
        ...values,
        [HONEYPOT_FIELD]: honeypot,
        _pageOpenedAt: openedAt,
      };
      for (const field of form?.fields ?? []) {
        if (field.type === 'checkbox') payload[field.key] = checked[field.key] ? 'true' : 'false';
      }
      return api.post<{ success: boolean; message: string }>(`/public/forms/${formId}/submit`, payload);
    },
    onSuccess: () => setStatus('success'),
    onError: () => {
      setStatus('error');
      setError(t('feedbackRenderer.notSent'));
    },
  });

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    if (!form) return;

    for (const field of form.fields) {
      if (field.type === 'checkbox') {
        if (field.required && !checked[field.key]) {
          setStatus('error');
          setError(field.label);
          return;
        }
        continue;
      }
      const value = values[field.key] ?? '';
      if (field.required && !value.trim()) {
        setStatus('error');
        setError(t('feedbackRenderer.requiredField', { label: field.label }));
        return;
      }
      if (field.type === 'email' && value && !value.includes('@')) {
        setStatus('error');
        setError(t('feedbackRenderer.invalidEmail', { label: field.label }));
        return;
      }
    }

    setStatus('submitting');
    submitMutation.mutate();
  };

  if (!formId) {
    return (
      <div className="rounded-lg border border-dashed border-gray-300 p-6 text-center text-sm text-gray-500">
        {t('feedbackRenderer.selectForm')}
      </div>
    );
  }

  if (isLoading) return <div className="py-8 text-center text-sm text-gray-400">{t('feedbackRenderer.loadingForm')}</div>;

  if (!form) {
    return (
      <div className="rounded-lg border border-dashed border-red-300 p-6 text-center text-sm text-red-500">
        {t('feedbackRenderer.formNotFound')}
      </div>
    );
  }

  if (status === 'success') {
    return (
      <div className="rounded-lg bg-green-50 p-6 text-center text-green-700">{form.successMessage}</div>
    );
  }

  const renderField = (field: FormField) => {
    const common = {
      className: 'w-full rounded border px-3 py-2 text-sm',
      value: values[field.key] ?? '',
      onChange: (e: React.ChangeEvent<HTMLInputElement | HTMLTextAreaElement | HTMLSelectElement>) =>
        setValues((v) => ({ ...v, [field.key]: e.target.value })),
    };

    switch (field.type) {
      case 'textarea':
        return <textarea {...common} rows={4} placeholder={field.placeholder ?? ''} />;
      case 'select':
        return (
          <select {...common}>
            <option value="">{t('feedbackRenderer.select')}</option>
            {field.options?.map((opt) => (
              <option key={opt} value={opt}>{opt}</option>
            ))}
          </select>
        );
      case 'checkbox':
        return (
          <label className="flex items-start gap-2 text-sm">
            <input
              type="checkbox"
              className="mt-0.5"
              checked={checked[field.key] ?? false}
              onChange={(e) => setChecked((c) => ({ ...c, [field.key]: e.target.checked }))}
            />
            {field.label}
          </label>
        );
      default:
        return (
          <input
            {...common}
            type={field.type === 'email' ? 'email' : field.type === 'number' ? 'number' : 'text'}
            placeholder={field.placeholder ?? ''}
          />
        );
    }
  };

  return (
    <div className={layout === 'two-columns' ? 'grid gap-6 md:grid-cols-2' : 'max-w-xl'}>
      <div>
        <h3 className="mb-4 text-xl font-semibold">{title}</h3>
      </div>
      <form onSubmit={handleSubmit} className="space-y-4" noValidate>
        <div className="hidden" aria-hidden="true">
          <label>
            {t('feedbackRenderer.honeypotLabel')}
            <input name={HONEYPOT_FIELD} value={honeypot} onChange={(e) => setHoneypot(e.target.value)} autoComplete="off" tabIndex={-1} />
          </label>
        </div>
        {form.fields.map((field) => (
          <div key={field.key}>
            {field.type !== 'checkbox' && (
              <label className="mb-1 block text-sm font-medium">
                {field.label}
                {field.required && <span className="text-red-500"> *</span>}
              </label>
            )}
            {renderField(field)}
          </div>
        ))}
        {status === 'error' && <p className="text-sm text-red-600">{error}</p>}
        <button
          type="submit"
          disabled={status === 'submitting'}
          className="rounded bg-blue-600 px-6 py-2.5 text-sm font-medium text-white hover:bg-blue-700 disabled:opacity-50"
        >
          {status === 'submitting' ? t('feedbackRenderer.submitting') : form.submitLabel}
        </button>
      </form>
    </div>
  );
}