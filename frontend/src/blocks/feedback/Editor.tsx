import { useQuery } from '@tanstack/react-query';
import type { BlockEditorProps } from '../../shared/blocks/types';
import { api } from '../../shared/api';
import type { FormField } from '../../shared/types';

const DEFAULT_FIELDS: FormField[] = [
  { key: 'name', label: 'Имя', type: 'text', required: true, placeholder: 'Ваше имя' },
  { key: 'phone', label: 'Телефон', type: 'phone', required: true, placeholder: '+7...' },
  { key: 'message', label: 'Сообщение', type: 'textarea', required: false },
];

export function FeedbackEditor({ block, onChange }: BlockEditorProps) {
  const props = block.props;
  const formId = (props.formId as string | null) ?? null;

  const { data: forms, isLoading } = useQuery({
    queryKey: ['forms'],
    queryFn: () => api.get<Array<{ id: string; name: string }>>('/forms'),
  });

  const createForm = async () => {
    const res = await api.post<{ id: string }>('/forms', {
      name: 'Заявка с лендинга',
      fields: DEFAULT_FIELDS,
      submitLabel: 'Отправить',
      successMessage: 'Спасибо! Мы свяжемся с вами.',
    });
    onChange({ ...props, formId: res.id });
  };

  return (
    <div className="space-y-3">
      <label className="block">
        <span className="text-sm">Форма</span>
        {isLoading ? (
          <div className="mt-1 text-sm text-gray-400">Загрузка...</div>
        ) : (
          <select
            className="mt-1 w-full rounded border p-2 text-sm"
            value={formId ?? ''}
            onChange={(e) => onChange({ ...props, formId: e.target.value || null })}
          >
            <option value="">— не выбрана —</option>
            {forms?.map((f) => (
              <option key={f.id} value={f.id}>{f.name}</option>
            ))}
          </select>
        )}
      </label>
      {!formId && (
        <button
          type="button"
          className="w-full rounded bg-blue-600 px-3 py-2 text-sm text-white hover:bg-blue-700"
          onClick={createForm}
        >
          Создать форму с полями по умолчанию
        </button>
      )}
      {formId && (
        <a
          href={`/admin/forms/${formId}/submissions`}
          target="_blank"
          rel="noreferrer"
          className="block rounded bg-gray-100 px-3 py-2 text-center text-sm hover:bg-gray-200"
        >
          Посмотреть заявки
        </a>
      )}
      <label className="block">
        <span className="text-sm">Заголовок</span>
        <input
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.title ?? '')}
          onChange={(e) => onChange({ ...props, title: e.target.value })}
        />
      </label>
      <label className="block">
        <span className="text-sm">Раскладка</span>
        <select
          className="mt-1 w-full rounded border p-2 text-sm"
          value={String(props.layout ?? 'stack')}
          onChange={(e) => onChange({ ...props, layout: e.target.value })}
        >
          <option value="stack">В столбик</option>
          <option value="two-columns">Две колонки</option>
        </select>
      </label>
    </div>
  );
}