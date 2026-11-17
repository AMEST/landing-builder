import { Navigate, Outlet, NavLink } from 'react-router-dom';
import { useAuth } from '../../features/auth/store';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import { useT, type TKey } from '../../i18n';
import { hasPermission, permissions, type Permission } from '../../shared/permissions';

const navigation: { path: string; label: TKey; permission: Permission }[] = [
  { path: '/admin', label: 'nav.pages', permission: permissions.pages },
  { path: '/admin/forms', label: 'nav.forms', permission: permissions.forms },
  { path: '/admin/submissions', label: 'nav.submissions', permission: permissions.submissions },
  { path: '/admin/media', label: 'nav.media', permission: permissions.media },
  { path: '/admin/settings', label: 'nav.settings', permission: permissions.settings },
  { path: '/admin/domains', label: 'nav.domains', permission: permissions.domains },
  { path: '/admin/users', label: 'nav.users', permission: permissions.users },
];

export function AdminLayout() {
  const { user, logout } = useAuth();
  const t = useT();
  useAdminPageTitle(t('nav.admin'));
  if (!user) return <Navigate to="/admin/login" replace />;
  return (
    <div className="flex min-h-screen">
      <aside className="w-64 shrink-0 border-r bg-gray-50 p-4">
        <h1 className="mb-3 text-lg font-semibold">{t('nav.admin')}</h1>
        <p className="mb-5 break-words text-sm text-gray-600">{user.login} · {t(('users.role.' + user.role) as TKey)}</p>
        <nav className="space-y-1 text-sm">
          {navigation.filter((item) => hasPermission(user, item.permission)).map((item) =>
            <NavLink key={item.path} to={item.path} end={item.path === '/admin'}
              className={({ isActive }) => 'block rounded px-3 py-2 hover:bg-gray-200' + (isActive ? ' bg-gray-200 font-medium' : '')}>
              {t(item.label)}
            </NavLink>)}
          <NavLink to="/admin/change-password" className="block rounded px-3 py-2 hover:bg-gray-200">
            {t('nav.changePassword')}
          </NavLink>
        </nav>
        <button onClick={() => { void logout().catch(() => {}); }}
          className="mt-6 w-full rounded bg-gray-200 px-3 py-2 text-sm hover:bg-gray-300">
          {t('nav.logout')}
        </button>
      </aside>
      <main className="min-w-0 flex-1 p-6"><Outlet /></main>
    </div>
  );
}
