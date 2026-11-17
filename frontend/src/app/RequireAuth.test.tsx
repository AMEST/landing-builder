// @vitest-environment jsdom
import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { useEffect } from 'react';
import { RequireAuth } from './RequireAuth';
import { useAuth } from '../features/auth/store';
import { permissions } from '../shared/permissions';

afterEach(() => { cleanup(); useAuth.getState().clearSession(); });

describe('route permissions', () => {
  it('blocks a forbidden route before mounting private content', () => {
    useAuth.setState({ status: 'authenticated', user: {
      id: 'manager', login: 'person', role: 'manager', permissions: [permissions.submissions],
    } });
    const mount = vi.fn();
    function Private() { useEffect(mount, []); return <div>Private users</div>; }
    render(<MemoryRouter><RequireAuth permission={permissions.users}><Private /></RequireAuth></MemoryRouter>);
    expect(screen.getByRole('alert').textContent).toContain('403');
    expect(mount).not.toHaveBeenCalled();
    expect(screen.queryByText('Private users')).toBeNull();
  });
  it('mounts allowed content for an editor', () => {
    useAuth.setState({ status: 'authenticated', user: {
      id: 'editor', login: 'person', role: 'editor', permissions: [permissions.pages],
    } });
    render(<MemoryRouter><RequireAuth permission={permissions.pages}><div>Page editor</div></RequireAuth></MemoryRouter>);
    expect(screen.getByText('Page editor')).toBeTruthy();
  });
});
