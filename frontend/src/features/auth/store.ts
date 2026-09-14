import { create } from 'zustand';
import type { UserInfo } from '../../shared/types';
import { api } from '../../shared/api';

type AuthStatus = 'loading' | 'authenticated' | 'anonymous';

interface AuthState {
  user: UserInfo | null;
  status: AuthStatus;
  init: () => Promise<void>;
  login: (login: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
}

export const useAuth = create<AuthState>((set) => ({
  user: null,
  status: 'loading',

  async init() {
    try {
      const user = await api.get<UserInfo>('/auth/me');
      set({ user, status: 'authenticated' });
    } catch {
      set({ user: null, status: 'anonymous' });
    }
  },

  async login(login, password) {
    const user = await api.post<UserInfo>('/auth/login', { login, password });
    set({ user, status: 'authenticated' });
  },

  async logout() {
    await api.post('/auth/logout');
    set({ user: null, status: 'anonymous' });
  },
}));