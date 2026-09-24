import { Navigate, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../../features/auth/store';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import { useT } from '../../i18n';

export function AdminLayout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const t = useT();

  useAdminPageTitle(t('nav.admin'));

  if (!user) return <Navigate to="/admin/login" replace />;

  return (
    <div className="flex min-h-screen">
      <aside className="w-64 border-r bg-gray-50 p-4">
        <h1 className="mb-6 text-lg font-semibold">{t('nav.admin')}</h1>
        <nav className="space-y-1 text-sm">
          <a href="/admin" className="block rounded px-3 py-2 hover:bg-gray-200">{t('nav.pages')}</a>
          <a href="/admin/forms" className="block rounded px-3 py-2 hover:bg-gray-200">{t('nav.forms')}</a>
          <a href="/admin/submissions" className="block rounded px-3 py-2 hover:bg-gray-200">{t('nav.submissions')}</a>
          <a href="/admin/media" className="block rounded px-3 py-2 hover:bg-gray-200">{t('nav.media')}</a>
          <a href="/admin/settings" className="block rounded px-3 py-2 hover:bg-gray-200">{t('nav.settings')}</a>
          <a href="/admin/domains" className="block rounded px-3 py-2 hover:bg-gray-200">{t('nav.domains')}</a>
          <a href="/admin/change-password" className="block rounded px-3 py-2 hover:bg-gray-200">{t('nav.changePassword')}</a>
        </nav>
        <button
          onClick={() => { logout(); navigate('/admin/login', { replace: true }); }}
          className="mt-6 w-full rounded bg-gray-200 px-3 py-2 text-sm hover:bg-gray-300"
        >
          {t('nav.logout')}
        </button>
      </aside>
      <main className="flex-1 p-6">
        <Outlet />
      </main>
    </div>
  );
}