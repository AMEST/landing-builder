import { Navigate, Outlet, useNavigate } from 'react-router-dom';
import { useAuth } from '../../features/auth/store';
import { useAdminPageTitle } from '../../shared/usePageTitle';

export function AdminLayout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  useAdminPageTitle('Admin');

  if (!user) return <Navigate to="/admin/login" replace />;

  return (
    <div className="flex min-h-screen">
      <aside className="w-64 border-r bg-gray-50 p-4">
        <h1 className="mb-6 text-lg font-semibold">Админка</h1>
        <nav className="space-y-1 text-sm">
          <a href="/admin" className="block rounded px-3 py-2 hover:bg-gray-200">Страницы</a>
          <a href="/admin/forms" className="block rounded px-3 py-2 hover:bg-gray-200">Формы</a>
          <a href="/admin/submissions" className="block rounded px-3 py-2 hover:bg-gray-200">Заявки</a>
          <a href="/admin/media" className="block rounded px-3 py-2 hover:bg-gray-200">Медиа</a>
          <a href="/admin/settings" className="block rounded px-3 py-2 hover:bg-gray-200">Настройки</a>
          <a href="/admin/change-password" className="block rounded px-3 py-2 hover:bg-gray-200">Смена пароля</a>
        </nav>
        <button
          onClick={() => { logout(); navigate('/admin/login', { replace: true }); }}
          className="mt-6 w-full rounded bg-gray-200 px-3 py-2 text-sm hover:bg-gray-300"
        >
          Выйти
        </button>
      </aside>
      <main className="flex-1 p-6">
        <Outlet />
      </main>
    </div>
  );
}