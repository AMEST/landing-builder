// @vitest-environment jsdom
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { QueryClientProvider } from '@tanstack/react-query';
import { UsersPage } from './UsersPage';
import { useAuth } from '../auth/store';
import { queryClient } from '../../shared/queryClient';
import { permissions } from '../../shared/permissions';

const admin = { id: 'original', login: 'person', role: 'admin' as const, permissions: [permissions.users] };
const original = { ...admin, isProtected: true, isActive: true, revision: 1,
  createdAt: new Date().toISOString(), updatedAt: new Date().toISOString(), lastLoginAt: null };
let created: Record<string, unknown> | null = null;

beforeEach(() => {
  useAuth.getState().clearSession();
  useAuth.setState({ status: 'authenticated', user: admin });
  created = null;
  vi.stubGlobal('fetch', vi.fn(async (path: string, init?: RequestInit) => {
    if (path.endsWith('/auth/me')) return new Response(JSON.stringify(admin));
    if (init?.method === 'POST') {
      created = JSON.parse(init.body as string);
      return new Response(JSON.stringify({ ...original, ...created, id: 'created', isProtected: false }), { status: 201 });
    }
    return new Response(JSON.stringify({ items: [original], total: 1, page: 1, pageSize: 25 }));
  }));
});
afterEach(() => { cleanup(); useAuth.getState().clearSession(); vi.unstubAllGlobals(); vi.restoreAllMocks(); });

describe('user management', () => {
  it('protects original admin while keeping password reset available', async () => {
    render(<QueryClientProvider client={queryClient}><UsersPage /></QueryClientProvider>);
    const badge = await screen.findByText('Original administrator');
    const row = badge.closest('tr')!;
    expect(within(row).getByRole('button', { name: 'Change role' }).hasAttribute('disabled')).toBe(true);
    expect(within(row).getByRole('button', { name: 'Delete' }).hasAttribute('disabled')).toBe(true);
    expect(within(row).getByRole('button', { name: 'Set password' }).hasAttribute('disabled')).toBe(false);
  });
  it('creates a manager with an explicit role through the dialog', async () => {
    render(<QueryClientProvider client={queryClient}><UsersPage /></QueryClientProvider>);
    fireEvent.click(screen.getByRole('button', { name: 'Create user' }));
    const dialog = screen.getByRole('dialog');
    fireEvent.change(within(dialog).getByLabelText('Login'), { target: { value: 'new_person' } });
    fireEvent.change(within(dialog).getByLabelText(/New password/), { target: { value: 'generated-fixture-password' } });
    fireEvent.click(within(dialog).getByRole('button', { name: 'Save' }));
    await waitFor(() => expect(created).toEqual({
      login: 'new_person', password: 'generated-fixture-password', role: 'manager',
    }));
    await waitFor(() => expect(screen.queryByRole('dialog')).toBeNull());
  });
  it('returns to the previous page after deleting the last user on a page', async () => {
    const removable = { ...original, id: 'removable', login: 'last_person', isProtected: false };
    let removed = false;
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const fetch = vi.fn(async (path: string, init?: RequestInit) => {
      if (init?.method === 'DELETE') {
        expect(path).toBe('/api/users/removable?expectedRevision=1');
        removed = true;
        return new Response(null, { status: 204 });
      }
      const page = Number(new URL(path, 'http://localhost').searchParams.get('page'));
      return new Response(JSON.stringify({
        items: page === 1 ? [original] : removed ? [] : [removable],
        total: removed ? 25 : 26, page, pageSize: 25,
      }));
    });
    vi.stubGlobal('fetch', fetch);
    render(<QueryClientProvider client={queryClient}><UsersPage /></QueryClientProvider>);
    fireEvent.click(await screen.findByRole('button', { name: /Next/ }));
    const user = await screen.findByText('last_person');
    fireEvent.click(within(user.closest('tr')!).getByRole('button', { name: 'Delete' }));
    await waitFor(() => {
      expect(removed).toBe(true);
      expect(screen.getByText('Original administrator')).toBeDefined();
      expect(screen.queryByText('last_person')).toBeNull();
      expect(screen.queryByRole('button', { name: /Next/ })).toBeNull();
    });
  });
});
