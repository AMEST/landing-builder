import { allowedReturnPath } from '../../shared/permissions';
import { useEffect, useState } from 'react';
import { useNavigate, useLocation } from 'react-router-dom';
import { useAuth } from '../../features/auth/store';
import { ApiError } from '../../shared/api';
import { useAdminPageTitle } from '../../shared/usePageTitle';
import { FullPageLoader } from '../../shared/ui/FullPageLoader';
import { useT } from '../../i18n';

export function LoginPage() {
  const t = useT();
  useAdminPageTitle(t('login.title'));
  const { user, status, init, login } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [loginValue, setLogin] = useState('');
  const [password, setPassword] = useState('');
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(false);

  useEffect(() => {
    if (status === 'loading') init();
  }, [status, init]);

  useEffect(() => {
    if (status === 'authenticated' && user)
      navigate(allowedReturnPath(user, location.state?.from), { replace: true });
  }, [status, user, navigate, location.state]);

  if (status === 'loading') return <FullPageLoader />;

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError('');
    setLoading(true);
    try {
      await login(loginValue, password);
    } catch (err) {
      if (err instanceof ApiError) setError(err.message);
      else setError(t('login.networkError'));
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="flex min-h-screen items-center justify-center bg-gray-50 px-4">
      <form onSubmit={handleSubmit} className="w-full max-w-sm space-y-4 rounded-lg bg-white p-8 shadow">
        <h1 className="text-center text-xl font-semibold">{t('login.heading')}</h1>
        <div>
          <label className="mb-1 block text-sm font-medium">{t('login.login')}</label>
          <input
            className="w-full rounded border px-3 py-2 text-sm"
            value={loginValue}
            onChange={(e) => setLogin(e.target.value)}
            autoFocus
            autoComplete="username"
          />
        </div>
        <div>
          <label className="mb-1 block text-sm font-medium">{t('login.password')}</label>
          <input
            type="password"
            className="w-full rounded border px-3 py-2 text-sm"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            autoComplete="current-password"
          />
        </div>
        {error && <p className="text-sm text-red-600">{error}</p>}
        <button
          type="submit"
          disabled={loading}
          className="w-full rounded bg-blue-600 py-2 text-sm font-medium text-white hover:bg-blue-700 disabled:opacity-50"
        >
          {loading ? t('login.submitting') : t('login.submit')}
        </button>
      </form>
    </div>
  );
}
