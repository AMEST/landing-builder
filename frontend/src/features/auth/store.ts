import { create } from 'zustand';
import type { UserInfo } from '../../shared/types';
import { api } from '../../shared/api';
import { queryClient } from '../../shared/queryClient';
import { onSessionFailure } from '../../shared/sessionEvents';
import { useEditor } from '../../editor/store';

type AuthStatus = 'loading' | 'authenticated' | 'anonymous';

interface AuthState {
  user: UserInfo | null;
  status: AuthStatus;
  init: () => Promise<void>;
  login: (login: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
  clearSession: () => void;
}

let refresh: Promise<void> | null = null;
let generation = 0;

function clearProtectedData() {
  void queryClient.cancelQueries();
  queryClient.clear();
  useEditor.getState().reset();
}

export const useAuth = create<AuthState>((set, get) => ({
  user: null,
  status: 'loading',

  clearSession() {
    generation++;
    clearProtectedData();
    set({ user: null, status: 'anonymous' });
  },

  async init() {
    if (refresh) return refresh;
    const currentGeneration = generation;
    refresh = (async () => {
      try {
        const user = await api.get<UserInfo>('/auth/me');
        if (currentGeneration === generation) {
          const previous = get().user;
          if (previous && (previous.id !== user.id || previous.role !== user.role
            || previous.permissions.join('|') !== user.permissions.join('|'))) {
            generation++;
            clearProtectedData();
          }
          set({ user, status: 'authenticated' });
        }
      } catch {
        if (currentGeneration === generation) get().clearSession();
      } finally {
        refresh = null;
      }
    })();
    return refresh;
  },

  async login(login, password) {
    get().clearSession();
    const currentGeneration = generation;
    const user = await api.post<UserInfo>('/auth/login', { login, password });
    if (currentGeneration === generation) set({ user, status: 'authenticated' });
  },

  async logout() {
    get().clearSession();
    await api.post('/auth/logout');
  },
}));

onSessionFailure((status) => {
  if (status === 401) useAuth.getState().clearSession();
  else if (useAuth.getState().user) void useAuth.getState().init();
});
