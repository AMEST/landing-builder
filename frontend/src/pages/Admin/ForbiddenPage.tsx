import { Link } from 'react-router-dom';
import { useT } from '../../i18n';
import { useAuth } from '../../features/auth/store';
import { defaultAdminPath } from '../../shared/permissions';

export function ForbiddenPage() {
  const t = useT();
  const user = useAuth((state) => state.user);
  return <div role="alert" className="p-8">
    <h1 className="mb-3 text-xl font-semibold">403 — {t('access.denied')}</h1>
    <Link className="text-blue-600 hover:underline" to={user ? defaultAdminPath(user) : '/admin/login'}>
      {t('access.back')}
    </Link>
  </div>;
}
