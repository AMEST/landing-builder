import { useEffect } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import type { ReactNode } from 'react';
import { useAuth } from '../features/auth/store';
import { FullPageLoader } from '../shared/ui/FullPageLoader';

export function RequireAuth({ children }: { children: ReactNode }) {
  const { user, status, init } = useAuth();
  const location = useLocation();

  useEffect(() => {
    if (status === 'loading') init();
  }, [status, init]);

  if (status === 'loading') return <FullPageLoader />;

  if (status === 'anonymous' || user === null) {
    return <Navigate to="/admin/login" state={{ from: location.pathname }} replace />;
  }

  return <>{children}</>;
}