import { describe, expect, it } from 'vitest';
import { allowedReturnPath, defaultAdminPath, hasPermission, permissions } from './permissions';
import type { UserInfo } from './types';

const manager: UserInfo = { id: 'manager', login: 'person', role: 'manager', permissions: [permissions.submissions, permissions.formOptions] };
const editor: UserInfo = { id: 'editor', login: 'person', role: 'editor', permissions: [permissions.pages, permissions.forms, permissions.media, permissions.submissions] };

describe('role navigation', () => {
  it('opens submissions for managers and pages for editors', () => {
    expect(defaultAdminPath(manager)).toBe('/admin/submissions');
    expect(defaultAdminPath(editor)).toBe('/admin');
  });
  it('rejects unavailable routes and external redirect targets', () => {
    for (const path of ['/admin/users', '/admin/editor/page', '//example.test', 'https://example.test', '/\\example.test'])
      expect(allowedReturnPath(manager, path)).toBe('/admin/submissions');
    expect(allowedReturnPath(editor, '/admin/settings')).toBe('/admin');
  });
  it('preserves allowed internal return routes and query strings', () => {
    expect(allowedReturnPath(manager, '/admin/submissions?status=new')).toBe('/admin/submissions?status=new');
    expect(allowedReturnPath(editor, '/preview/page')).toBe('/preview/page');
    expect(allowedReturnPath(manager, '/admin/change-password')).toBe('/admin/change-password');
  });
  it('grants no permission to an absent user', () => {
    expect(hasPermission(null, permissions.users)).toBe(false);
    expect(hasPermission(manager, permissions.forms)).toBe(false);
  });
});
