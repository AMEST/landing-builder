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
      <RequireAuth>
        <PreviewPage />
      </RequireAuth>
    ),
  },
  {
    path: '/admin/editor/:id',
    element: (
      <RequireAuth>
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
      { index: true, element: <PagesList /> },
      { path: 'forms', element: <FormsList /> },
      { path: 'forms/:id', element: <FormEditor /> },
      { path: 'submissions', element: <SubmissionsTable /> },
      { path: 'media', element: <MediaLibrary /> },
      { path: 'settings', element: <SettingsPage /> },
      { path: 'domains', element: <VirtualHostsSection /> },
      { path: 'change-password', element: <ChangePasswordPage /> },
      { path: '*', element: <div>{t('nav.inDevelopment')}</div> },
    ],
  },
]);