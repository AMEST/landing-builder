import { useEffect, useState } from 'react';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api, ApiError } from '../../shared/api';
import type { PagedUsers, UserInfo, UserRecord } from '../../shared/types';
import { useAuth } from '../auth/store';
import { useT, type TKey } from '../../i18n';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import { FullPageLoader } from '../../shared/ui/FullPageLoader';

type Role = UserInfo['role'];
const roles: Role[] = ['admin', 'editor', 'manager'];
type Dialog = { kind: 'create' } | { kind: 'role' | 'password'; user: UserRecord };

export function UsersPage() {
  const t = useT();
  useAdminPageTitle(t('users.title'));
  const currentUser = useAuth((state) => state.user);
  const qc = useQueryClient();
  const [search, setSearch] = useState('');
  const [role, setRole] = useState('');
  const [page, setPage] = useState(1);
  const [dialog, setDialog] = useState<Dialog | null>(null);
  const params = new URLSearchParams({ search, page: String(page), pageSize: '25' });
  if (role) params.set('role', role);
  const query = useQuery({
    queryKey: ['users', search, role, page],
    queryFn: () => api.get<PagedUsers>('/users?' + params),
  });
  useEffect(() => {
    if (query.data) {
      const lastPage = Math.max(1, Math.ceil(query.data.total / 25));
      if (page > lastPage) setPage(lastPage);
    }
  }, [page, query.data?.total]);
  const remove = useMutation({
    mutationFn: (user: UserRecord) => api.delete('/users/' + user.id + '?expectedRevision=' + user.revision),
    onSuccess: () => { void qc.invalidateQueries({ queryKey: ['users'] }); },
    onError: () => { void qc.invalidateQueries({ queryKey: ['users'] }); },
  });

  return <div>
    <div className="mb-5 flex items-center justify-between gap-3">
      <h2 className="text-xl font-semibold">{t('users.title')}</h2>
      <button onClick={() => setDialog({ kind: 'create' })} className="rounded bg-blue-600 px-4 py-2 text-sm text-white">
        {t('users.create')}
      </button>
    </div>
    <div className="mb-4 flex flex-wrap gap-3">
      <label className="text-sm">{t('users.search')}
        <input className="ml-2 rounded border px-3 py-2" value={search} maxLength={128}
          onChange={(event) => { setSearch(event.target.value); setPage(1); }} />
      </label>
      <label className="text-sm">{t('users.role')}
        <select className="ml-2 rounded border px-3 py-2" value={role}
          onChange={(event) => { setRole(event.target.value); setPage(1); }}>
          <option value="">{t('users.allRoles')}</option>
          {roles.map((value) => <option key={value} value={value}>{t(('users.role.' + value) as TKey)}</option>)}
        </select>
      </label>
    </div>
    {(query.error || remove.error) && <p role="alert" className="mb-3 text-sm text-red-600">
      {(query.error || remove.error)?.message}
    </p>}
    {query.isLoading ? <FullPageLoader /> : <div className="overflow-x-auto">
      <table className="w-full text-left text-sm">
        <thead className="border-b bg-gray-50"><tr>
          <th className="p-3">{t('users.login')}</th><th className="p-3">{t('users.role')}</th>
          <th className="p-3">{t('users.created')}</th><th className="p-3">{t('users.lastLogin')}</th>
          <th className="p-3">{t('users.actions')}</th>
        </tr></thead>
        <tbody>{query.data?.items.map((user) => {
          const locked = user.isProtected || user.id === currentUser?.id;
          return <tr key={user.id} className="border-b">
            <td className="p-3">{user.login}
              {user.isProtected && <span className="ml-2 rounded bg-amber-50 px-2 py-1 text-xs text-amber-800">{t('users.protected')}</span>}
            </td>
            <td className="p-3">{t(('users.role.' + user.role) as TKey)}</td>
            <td className="p-3">{new Date(user.createdAt).toLocaleString()}</td>
            <td className="p-3">{user.lastLoginAt ? new Date(user.lastLoginAt).toLocaleString() : '—'}</td>
            <td className="p-3"><div className="flex flex-wrap gap-2">
              <button disabled={locked} title={locked ? t(user.isProtected ? 'users.protectedHint' : 'users.selfHint') : ''}
                onClick={() => setDialog({ kind: 'role', user })} className="rounded border px-2 py-1 disabled:opacity-40">
                {t('users.changeRole')}
              </button>
              <button onClick={() => setDialog({ kind: 'password', user })} className="rounded border px-2 py-1">
                {t('users.setPassword')}
              </button>
              <button disabled={locked || remove.isPending}
                title={locked ? t(user.isProtected ? 'users.protectedHint' : 'users.selfHint') : ''}
                onClick={() => { if (window.confirm(t('users.confirmDelete', { login: user.login }))) remove.mutate(user); }}
                className="rounded border border-red-200 px-2 py-1 text-red-600 disabled:opacity-40">{t('common.delete')}</button>
            </div></td>
          </tr>;
        })}</tbody>
      </table>
      {query.data?.total === 0 && <p className="p-6 text-center text-gray-500">{t('users.empty')}</p>}
    </div>}
    {query.data && query.data.total > 25 && <div className="mt-4 flex items-center justify-center gap-3">
      <button disabled={page === 1} onClick={() => setPage(page - 1)}>{t('submissions.prev')}</button>
      <span>{page} / {Math.ceil(query.data.total / 25)}</span>
      <button disabled={page * 25 >= query.data.total} onClick={() => setPage(page + 1)}>{t('submissions.next')}</button>
    </div>}
    {dialog && <UserDialog key={dialog.kind + ('user' in dialog ? dialog.user.id : '')} dialog={dialog}
      onClose={() => setDialog(null)} onSaved={() => {
        setDialog(null);
        void qc.invalidateQueries({ queryKey: ['users'] });
        void useAuth.getState().init();
      }} />}
  </div>;
}

function UserDialog({ dialog, onClose, onSaved }: { dialog: Dialog; onClose: () => void; onSaved: () => void }) {
  const t = useT();
  const [login, setLogin] = useState('');
  const [password, setPassword] = useState('');
  const [role, setRole] = useState<Role>('user' in dialog ? dialog.user.role : 'manager');
  const [target, setTarget] = useState('user' in dialog ? dialog.user : null);
  const save = useMutation({
    mutationFn: async () => {
      if (dialog.kind === 'create') return api.post('/users', { login, password, role });
      if (!target) return;
      if (dialog.kind === 'role') return api.patch('/users/' + target.id + '/role', { role, expectedRevision: target.revision });
      return api.post('/users/' + target.id + '/password', { newPassword: password, expectedRevision: target.revision });
    },
    onSuccess: () => { setPassword(''); onSaved(); },
    onError: async (error) => {
      if (error instanceof ApiError && error.code === 'user_version_conflict' && target)
        try { setTarget(await api.get<UserRecord>('/users/' + target.id)); } catch { /* The original error stays visible. */ }
    },
  });
  const title = t(dialog.kind === 'create' ? 'users.create' : dialog.kind === 'role' ? 'users.changeRole' : 'users.setPassword');
  return <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4">
    <section role="dialog" aria-modal="true" aria-labelledby="user-dialog-title" className="w-full max-w-md rounded-lg bg-white p-6 shadow-xl">
      <h3 id="user-dialog-title" className="mb-4 text-lg font-semibold">{title}{target ? ' · ' + target.login : ''}</h3>
      <form className="space-y-4" onSubmit={(event) => { event.preventDefault(); if (!save.isPending) save.mutate(); }}>
        {dialog.kind === 'create' && <label className="block text-sm">{t('users.login')}
          <input autoFocus required minLength={3} maxLength={32} autoComplete="off" value={login}
            onChange={(event) => setLogin(event.target.value)} className="mt-1 w-full rounded border p-2" />
        </label>}
        {dialog.kind !== 'password' && <label className="block text-sm">{t('users.role')}
          <select value={role} onChange={(event) => setRole(event.target.value as Role)} className="mt-1 w-full rounded border p-2">
            {roles.map((value) => <option key={value} value={value}>{t(('users.role.' + value) as TKey)}</option>)}
          </select>
        </label>}
        {dialog.kind !== 'role' && <label className="block text-sm">{t('users.password')}
          <input type="password" required minLength={8} maxLength={128} autoComplete="new-password" value={password}
            onChange={(event) => setPassword(event.target.value)} className="mt-1 w-full rounded border p-2" />
          <span className="mt-1 block text-xs text-gray-500">{t('users.passwordHint')}</span>
        </label>}
        {save.error && <p role="alert" className="text-sm text-red-600">{save.error.message}</p>}
        <div className="flex justify-end gap-2">
          <button type="button" disabled={save.isPending} onClick={onClose} className="rounded border px-4 py-2 text-sm">{t('common.cancel')}</button>
          <button disabled={save.isPending} className="rounded bg-blue-600 px-4 py-2 text-sm text-white disabled:opacity-40">
            {t(save.isPending ? 'common.saving' : 'common.save')}
          </button>
        </div>
      </form>
    </section>
  </div>;
}
