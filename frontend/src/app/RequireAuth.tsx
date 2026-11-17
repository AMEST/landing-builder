import { useEffect } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import type { ReactNode } from 'react';
import { useAuth } from '../features/auth/store';
import { FullPageLoader } from '../shared/ui/FullPageLoader';
import { hasPermission, type Permission } from '../shared/permissions';
import { ForbiddenPage } from '../pages/Admin/ForbiddenPage';

export function RequireAuth({ children, permission }: { children: ReactNode; permission?: Permission }) {
  const { user, status, init } = useAuth();
  const location = useLocation();

  useEffect(() => { if (status === 'loading') void init(); }, [status, init]);

  if (status === 'loading') return <FullPageLoader />;
  if (status === 'anonymous' || user === null)
    return <Navigate to="/admin/login" state={{ from: location.pathname + location.search }} replace />;
  if (permission && !hasPermission(user, permission)) return <ForbiddenPage />;
  return <>{children}</>;
}
