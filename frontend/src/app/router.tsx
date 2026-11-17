import { createBrowserRouter } from 'react-router-dom';
import { PublicPage } from '../pages/PublicPage';
import { HomePage } from '../pages/HomePage';
import { PreviewPage } from '../pages/PreviewPage';
import { LoginPage } from '../pages/Login';
import { AdminLayout } from '../pages/Admin/AdminLayout';
import { EditorPage } from '../editor/EditorPage';
import { PagesList } from '../features/pages/PagesList';
import { MediaLibrary } from '../features/media/MediaLibrary';
import { FormsList } from '../features/forms/FormsList';
import { FormEditor } from '../features/forms/FormEditor';
import { SubmissionsTable } from '../features/submissions/SubmissionsTable';
import { SettingsPage } from '../features/settings/SettingsPage';
import { VirtualHostsSection } from '../features/virtualHosts/VirtualHostsSection';
import { ChangePasswordPage } from '../pages/Admin/ChangePasswordPage';
import { RequireAuth } from './RequireAuth';
import { t } from '../i18n';
import { UsersPage } from '../features/users/UsersPage';
import { useAuth } from '../features/auth/store';
import { hasPermission, permissions, type Permission } from '../shared/permissions';
import { Navigate } from 'react-router-dom';
import type { ReactNode } from 'react';

function restricted(element: ReactNode, permission: Permission) {
  return <RequireAuth permission={permission}>{element}</RequireAuth>;
}

function AdminHome() {
  const user = useAuth((state) => state.user);
  return hasPermission(user, permissions.pages) ? <PagesList /> : <Navigate to="/admin/submissions" replace />;
}

export const router = createBrowserRouter([
  {
    path: '/',
    element: <HomePage />,
  },
  {
    path: '/:slug',
    element: <PublicPage />,
  },
  {
    path: '/admin/login',
    element: <LoginPage />,
  },
  {
    path: '/preview/:id',
    element: (
      <RequireAuth permission={permissions.pages}>
        <PreviewPage />
      </RequireAuth>
    ),
  },
  {
    path: '/admin/editor/:id',
    element: (
      <RequireAuth permission={permissions.pages}>
        <EditorPage />
      </RequireAuth>
    ),
  },
  {
    path: '/admin',
    element: (
      <RequireAuth>
        <AdminLayout />
      </RequireAuth>
    ),
    children: [
      { index: true, element: <AdminHome /> },
      { path: 'forms', element: restricted(<FormsList />, permissions.forms) },
      { path: 'forms/:id', element: restricted(<FormEditor />, permissions.forms) },
      { path: 'submissions', element: restricted(<SubmissionsTable />, permissions.submissions) },
      { path: 'media', element: restricted(<MediaLibrary />, permissions.media) },
      { path: 'settings', element: restricted(<SettingsPage />, permissions.settings) },
      { path: 'domains', element: restricted(<VirtualHostsSection />, permissions.domains) },
      { path: 'users', element: restricted(<UsersPage />, permissions.users) },
      { path: 'change-password', element: <ChangePasswordPage /> },
      { path: '*', element: <div>{t('nav.inDevelopment')}</div> },
    ],
  },
]);
