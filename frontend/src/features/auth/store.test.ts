import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { useAuth } from './store';
import { useEditor } from '../../editor/store';
import { queryClient } from '../../shared/queryClient';
import { notifySessionFailure } from '../../shared/sessionEvents';
import { permissions } from '../../shared/permissions';

const admin = { id: 'admin', login: 'person', role: 'admin' as const, permissions: [permissions.users, permissions.pages] };

beforeEach(() => { useAuth.getState().clearSession(); });
afterEach(() => { vi.unstubAllGlobals(); useAuth.getState().clearSession(); });

describe('session state', () => {
  it('clears cached private data and editor history on a 401', () => {
    useAuth.setState({ user: admin, status: 'authenticated' });
    queryClient.setQueryData(['users'], ['private']);
    useEditor.setState({ pageId: 'page', title: 'private', dirty: true });
    notifySessionFailure(401);
    expect(useAuth.getState().status).toBe('anonymous');
    expect(queryClient.getQueryData(['users'])).toBeUndefined();
    expect(useEditor.getState().pageId).toBeNull();
    expect(useEditor.getState().dirty).toBe(false);
  });
  it('clears protected caches when fresh permissions change', async () => {
    useAuth.setState({ user: admin, status: 'authenticated' });
    queryClient.setQueryData(['users'], ['private']);
    const manager = { ...admin, role: 'manager', permissions: [permissions.submissions] };
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(JSON.stringify(manager))));
    await useAuth.getState().init();
    expect(useAuth.getState().user?.role).toBe('manager');
    expect(queryClient.getQueryData(['users'])).toBeUndefined();
  });
  it('ignores an old identity lookup after logout', async () => {
    let finish!: (response: Response) => void;
    vi.stubGlobal('fetch', vi.fn(() => new Promise<Response>((resolve) => { finish = resolve; })));
    const lookup = useAuth.getState().init();
    useAuth.getState().clearSession();
    finish(new Response(JSON.stringify(admin)));
    await lookup;
    expect(useAuth.getState().user).toBeNull();
  });
});
