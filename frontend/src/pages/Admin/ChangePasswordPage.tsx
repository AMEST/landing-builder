import { useAuth } from '../../features/auth/store';
import { useState } from 'react';
import { useMutation } from '@tanstack/react-query';
import { api, ApiError } from '../../shared/api';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import type { ChangePasswordRequest } from '../../shared/types';
import { useT } from '../../i18n';

export function ChangePasswordPage() {
  const t = useT();
  useAdminPageTitle(t('changePassword.title'));
  const [form, setForm] = useState<ChangePasswordRequest>({ currentPassword: '', newPassword: '' });
  const [confirm, setConfirm] = useState('');
  const [error, setError] = useState('');
  const [saved, setSaved] = useState(false);

  const change = useMutation({
    mutationFn: () => api.post<void>('/auth/change-password', form),
    onSuccess: () => {
      useAuth.getState().clearSession();
      setSaved(true);
      setError('');
      setForm({ currentPassword: '', newPassword: '' });
      setConfirm('');
    },
    onError: (err: unknown) => {
      setSaved(false);
      const message = err instanceof ApiError ? err.message : t('changePassword.errorGeneric');
      setError(err instanceof ApiError && err.code === 'wrong_password'
        ? t('changePassword.errorWrong')
        : err instanceof ApiError && err.code === 'weak_password'
          ? t('changePassword.errorWeak')
          : message);
    },
  });

  const submit = () => {
    setError('');
    setSaved(false);
    if (form.newPassword !== confirm) {
      setError(t('changePassword.mismatch'));
      return;
    }
    change.mutate();
  };

  return (
    <div className="max-w-md">
      <h2 className="mb-4 text-xl font-semibold">{t('changePassword.title')}</h2>

      <label className="mb-4 block">
        <span className="text-sm">{t('changePassword.current')}</span>
        <input
          type="password"
          className="mt-1 w-full rounded border p-2 text-sm"
          value={form.currentPassword}
          onChange={(e) => setForm({ ...form, currentPassword: e.target.value })}
        />
      </label>

      <label className="mb-4 block">
        <span className="text-sm">{t('changePassword.new')}</span>
        <input
          type="password"
          className="mt-1 w-full rounded border p-2 text-sm"
          value={form.newPassword}
          onChange={(e) => setForm({ ...form, newPassword: e.target.value })}
        />
      </label>

      <label className="mb-4 block">
        <span className="text-sm">{t('changePassword.confirm')}</span>
        <input
          type="password"
          className="mt-1 w-full rounded border p-2 text-sm"
          value={confirm}
          onChange={(e) => setConfirm(e.target.value)}
        />
      </label>

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}
      {saved && <p className="mb-3 text-sm text-green-600">{t('changePassword.success')}</p>}

      <button
        onClick={submit}
        disabled={change.isPending}
        className="rounded bg-blue-600 px-5 py-2 text-sm text-white hover:bg-blue-700 disabled:opacity-50"
      >
        {change.isPending ? t('common.saving') : t('changePassword.submit')}
      </button>
    </div>
  );
}
