import type { UserInfo } from './types';

export const permissions = {
  pages: 'pages.manage', forms: 'forms.manage', media: 'media.manage',
  submissions: 'submissions.manage', domains: 'domains.manage', settings: 'settings.manage',
  users: 'users.manage', contentBackup: 'backup.content.manage', mediaBackup: 'backup.media.manage',
  mcp: 'mcp.manage', domainOptions: 'pages.domain-options', formOptions: 'submissions.form-options',
} as const;

export type Permission = typeof permissions[keyof typeof permissions];

export function hasPermission(user: UserInfo | null, permission: Permission): boolean {
  return !!user?.permissions?.includes(permission);
}

export function defaultAdminPath(user: UserInfo): string {
  return hasPermission(user, permissions.pages) ? '/admin' : '/admin/submissions';
}

export function allowedReturnPath(user: UserInfo, path: unknown): string {
  if (typeof path !== 'string' || !path.startsWith('/') || path.startsWith('//') || path.includes('\\'))
    return defaultAdminPath(user);
  const pathname = path.split(/[?#]/)[0];
  if (pathname === '/admin/change-password') return path;
  const routes: [string, Permission][] = [
    ['/admin/users', permissions.users], ['/admin/settings', permissions.settings],
    ['/admin/domains', permissions.domains], ['/admin/forms', permissions.forms],
    ['/admin/media', permissions.media], ['/admin/submissions', permissions.submissions],
    ['/admin/editor', permissions.pages], ['/preview', permissions.pages],
  ];
  if (pathname === '/admin' && hasPermission(user, permissions.pages)) return path;
  return routes.some(([prefix, permission]) =>
    (pathname === prefix || pathname.startsWith(prefix + '/')) && hasPermission(user, permission))
    ? path : defaultAdminPath(user);
}
