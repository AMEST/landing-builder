import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api } from '../../shared/api';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import type { Form, FormField } from '../../shared/types';
import { FullPageLoader } from '../../shared/ui/FullPageLoader';
import { useT } from '../../i18n';

type Tab = 'general' | 'fields' | 'notifications' | 'antispam';

export function FormEditor() {
  const t = useT();
  const { id } = useParams<{ id: string }>();
  const isNew = id === 'new';
  const navigate = useNavigate();
  const qc = useQueryClient();

  const { data: form, isLoading } = useQuery({
    queryKey: ['form', id],
    queryFn: () => api.get<Form>(`/forms/${id}`),
    enabled: !isNew && !!id,
  });

  useAdminPageTitle(isNew ? t('formEditor.title.new') : t('formEditor.title.edit', { name: form?.name ?? id ?? '' }));

  const [name, setName] = useState('');
  const [submitLabel, setSubmitLabel] = useState('Submit');
  const [successMessage, setSuccessMessage] = useState('Thank you! We will contact you.');
  const [fields, setFields] = useState<FormField[]>([]);
  const [telegramEnabled, setTelegramEnabled] = useState(false);
  const [telegramChatId, setTelegramChatId] = useState('');
  const [telegramTemplate, setTelegramTemplate] = useState('');
  const [honeypotField, setHoneypotField] = useState('website');
  const [minSubmitTimeMs, setMinSubmitTimeMs] = useState(2000);
  const [tab, setTab] = useState<Tab>('general');
  const [error, setError] = useState('');

  useEffect(() => {
    if (form) {
      setName(form.name);
      setSubmitLabel(form.submitLabel);
      setSuccessMessage(form.successMessage);
      setFields([...form.fields]);
      setTelegramEnabled(form.notifications?.telegram?.enabled ?? false);
      setTelegramChatId(form.notifications?.telegram?.chatId ?? '');
      setTelegramTemplate(form.notifications?.telegram?.template ?? '');
      setHoneypotField(form.antiSpam?.honeypotField ?? 'website');
      setMinSubmitTimeMs(form.antiSpam?.minSubmitTimeMs ?? 2000);
    }
  }, [form?.id]);

  const mutation = useMutation({
    mutationFn: () => {
      const payload = {
        id: form?.id ?? '',
        name,
        createdAt: form?.createdAt ?? new Date().toISOString(),
        fields,
        submitLabel,
        successMessage,
        notifications: {
          telegram: telegramEnabled
            ? { enabled: true, chatId: telegramChatId, template: telegramTemplate }
            : null,
        },
        antiSpam: { honeypotField, minSubmitTimeMs },
      };
      return isNew
        ? api.post<Form>('/forms', payload)
        : api.put<Form>(`/forms/${id}`, payload);
    },
    onSuccess: (f) => {
      void qc.invalidateQueries({ queryKey: ['forms'] });
      navigate(`/admin/forms/${f.id}`);
    },
    onError: () => setError(t('formEditor.saveError')),
  });

  const save = () => {
    setError('');
    mutation.mutate();
  };

  if (isLoading) return <FullPageLoader />;

  const tabBtn = (key: Tab, label: string) => (
    <button
      key={key}
      onClick={() => setTab(key)}
      className={`rounded px-3 py-1 text-sm font-medium ${tab === key ? 'bg-blue-100 text-blue-700' : 'text-gray-600 hover:bg-gray-100'}`}
    >
      {label}
    </button>
  );

  return (
    <div className="max-w-2xl">
      <div className="mb-4 flex items-center gap-3">
        <button onClick={() => navigate('/admin/forms')} className="text-gray-500 hover:text-gray-700">←</button>
        <h2 className="text-xl font-semibold">{isNew ? t('formEditor.title.new') : t('formEditor.title.edit', { name })}</h2>
      </div>

      <div className="mb-4 flex gap-1 border-b pb-2">
        {tabBtn('general', t('formEditor.tab.general'))}
        {tabBtn('fields', t('formEditor.tab.fields', { count: fields.length }))}
        {tabBtn('notifications', t('formEditor.tab.notifications'))}
        {tabBtn('antispam', t('formEditor.tab.antispam'))}
      </div>

      {tab === 'general' && (
        <div className="space-y-4">
          <Input label={t('formEditor.general.name')} value={name} onChange={setName} required />
          <Input label={t('formEditor.general.submitLabel')} value={submitLabel} onChange={setSubmitLabel} />
          <Input label={t('formEditor.general.successMessage')} value={successMessage} onChange={setSuccessMessage} />
        </div>
      )}

      {tab === 'fields' && (
        <FieldsEditor fields={fields} onChange={setFields} />
      )}

      {tab === 'notifications' && (
        <div className="space-y-4">
          <label className="flex items-center gap-2">
            <input
              type="checkbox"
              checked={telegramEnabled}
              onChange={(e) => setTelegramEnabled(e.target.checked)}
              className="h-4 w-4"
            />
            <span className="text-sm">{t('formEditor.telegram.enabled')}</span>
          </label>
          {telegramEnabled && (
            <>
              <Input label={t('formEditor.telegram.chatId')} value={telegramChatId} onChange={setTelegramChatId} />
              <div>
                <span className="mb-1 block text-sm text-gray-600">{t('formEditor.telegram.template')}</span>
                <textarea
                  rows={4}
                  value={telegramTemplate}
                  onChange={(e) => setTelegramTemplate(e.target.value)}
                  placeholder={t('formEditor.telegram.templatePlaceholder')}
                  className="w-full rounded border p-2 font-mono text-sm"
                />
              </div>
            </>
          )}
        </div>
      )}

      {tab === 'antispam' && (
        <div className="space-y-4">
          <Input label={t('formEditor.antispam.honeypot')} value={honeypotField} onChange={setHoneypotField} />
          <Input label={t('formEditor.antispam.minTime')} value={String(minSubmitTimeMs)} onChange={(v) => setMinSubmitTimeMs(Number(v) || 2000)} />
        </div>
      )}

      {error && <p className="mt-4 text-sm text-red-500">{error}</p>}
      <div className="mt-6 flex justify-end gap-2">
        <button onClick={() => navigate('/admin/forms')} className="rounded border px-4 py-2 text-sm hover:bg-gray-50">{t('common.cancel')}</button>
        <button
          onClick={save}
          disabled={mutation.isPending || !name.trim()}
          className="rounded bg-blue-600 px-4 py-2 text-sm text-white hover:bg-blue-700 disabled:opacity-50"
        >
          {mutation.isPending ? t('common.saving') : t('common.save')}
        </button>
      </div>
    </div>
  );
}

function Input({ label, value, onChange, required }: { label: string; value: string; onChange: (v: string) => void; required?: boolean }) {
  return (
    <label className="block">
      <span className="mb-1 block text-sm text-gray-600">{label}{required && <span className="text-red-500"> *</span>}</span>
      <input
        className="w-full rounded border px-3 py-2 text-sm"
        value={value}
        onChange={(e) => onChange(e.target.value)}
      />
    </label>
  );
}

const FIELD_TYPES = ['text', 'email', 'phone', 'textarea', 'select', 'checkbox', 'number', 'date'] as const;

function FieldsEditor({ fields, onChange }: { fields: FormField[]; onChange: (f: FormField[]) => void }) {
  const t = useT();
  const update = (i: number, patch: Partial<FormField>) => {
    const next = fields.map((f, idx) => (idx === i ? { ...f, ...patch } : f));
    onChange(next);
  };
  const add = () => {
    onChange([...fields, { key: '', label: '', type: 'text', required: false, placeholder: '' }]);
  };
  const remove = (i: number) => {
    onChange(fields.filter((_, idx) => idx !== i));
  };
  const move = (i: number, dir: -1 | 1) => {
    const j = i + dir;
    if (j < 0 || j >= fields.length) return;
    const next = [...fields];
    [next[i], next[j]] = [next[j], next[i]];
    onChange(next);
  };
  const autoKey = (i: number) => {
    const slug = fields[i].label.toLowerCase().replace(/[^a-z0-9а-яё]+/g, '_').replace(/^_+|_+$/g, '').slice(0, 32);
    update(i, { key: slug || `field_${i}` });
  };

  return (
    <div className="space-y-3">
      {fields.map((field, i) => (
        <div key={i} className="rounded border bg-gray-50 p-3">
          <div className="mb-2 flex items-center gap-2 text-xs text-gray-400">
            <span>{i + 1}</span>
            <button onClick={() => move(i, -1)} className="px-1 hover:text-gray-700">↑</button>
            <button onClick={() => move(i, 1)} className="px-1 hover:text-gray-700">↓</button>
            <button onClick={() => remove(i)} className="ml-auto text-red-500 hover:underline">{t('formEditor.field.delete')}</button>
          </div>
          <div className="grid grid-cols-2 gap-2">
            <label className="block">
              <span className="mb-1 block text-xs text-gray-500">{t('formEditor.field.key')}</span>
              <div className="flex gap-1">
                <input className="flex-1 rounded border px-2 py-1 font-mono text-sm" value={field.key} onChange={(e) => update(i, { key: e.target.value })} />
                <button onClick={() => autoKey(i)} className="rounded border px-2 text-xs hover:bg-gray-100" title={t('formEditor.field.autoKey')}>⟳</button>
              </div>
            </label>
            <label className="block">
              <span className="mb-1 block text-xs text-gray-500">{t('formEditor.field.label')}</span>
              <input className="w-full rounded border px-2 py-1 text-sm" value={field.label} onChange={(e) => update(i, { label: e.target.value })} />
            </label>
            <label className="block">
              <span className="mb-1 block text-xs text-gray-500">{t('formEditor.field.type')}</span>
              <select className="w-full rounded border px-2 py-1 text-sm" value={field.type} onChange={(e) => update(i, { type: e.target.value as FormField['type'] })}>
                {FIELD_TYPES.map((tp) => <option key={tp} value={tp}>{tp}</option>)}
              </select>
            </label>
            <label className="block">
              <span className="mb-1 block text-xs text-gray-500">{t('formEditor.field.placeholder')}</span>
              <input className="w-full rounded border px-2 py-1 text-sm" value={field.placeholder ?? ''} onChange={(e) => update(i, { placeholder: e.target.value })} />
            </label>
          </div>
          <label className="mt-2 flex items-center gap-2 text-sm">
            <input type="checkbox" checked={field.required} onChange={(e) => update(i, { required: e.target.checked })} className="h-4 w-4" />
            {t('formEditor.field.required')}
          </label>
          {field.type === 'select' && (
            <div className="mt-2">
              <span className="mb-1 block text-xs text-gray-500">{t('formEditor.field.options')}</span>
              <input
                className="w-full rounded border px-2 py-1 text-sm"
                value={(field.options ?? []).join(', ')}
                onChange={(e) => update(i, { options: e.target.value.split(',').map(s => s.trim()).filter(Boolean) })}
              />
            </div>
          )}
        </div>
      ))}
      <button onClick={add} className="rounded border border-dashed px-3 py-2 text-sm text-gray-500 hover:bg-gray-50">
        {t('formEditor.field.add')}
      </button>
    </div>
  );
}