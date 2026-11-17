const API_URL = import.meta.env.VITE_API_URL ?? '/api';

import { t, useI18n } from '../i18n';
import { notifySessionFailure } from './sessionEvents';

export class ApiError extends Error {
  status: number;
  code?: string;

  constructor(status: number, message: string, code?: string) {
    super(message);
    this.status = status;
    this.code = code;
  }
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const res = await fetch(`${API_URL}${path}`, {
    ...options,
    credentials: 'include',
    headers: {
      ...(options.body instanceof FormData ? {} : { 'Content-Type': 'application/json' }),
      // Тексты ошибок API сервер локализует по Accept-Language. Шлём язык интерфейса,
      // а не браузера: он задаётся настройками сайта (I18nSync) и может отличаться.
      'Accept-Language': useI18n.getState().language,
      ...options.headers,
    },
  });

  if (!res.ok) {
    if ((res.status === 401 || res.status === 403) && path !== '/auth/login')
      notifySessionFailure(res.status);
    let message = t('errors.httpStatus', { status: res.status });
    let code: string | undefined;
    try {
      const body = await res.json();
      message = body.title ?? body.message ?? message;
      code = body.type ?? body.code;
    } catch {
      /* no body */
    }
    throw new ApiError(res.status, message, code);
  }

  if (res.status === 204) return undefined as T;
  return (await res.json()) as T;
}

export const api = {
  get: <T>(path: string) => request<T>(path),
  post: <T>(path: string, body?: unknown) =>
    request<T>(path, { method: 'POST', body: body === undefined ? undefined : JSON.stringify(body) }),
  put: <T>(path: string, body: unknown) =>
    request<T>(path, { method: 'PUT', body: JSON.stringify(body) }),
  patch: <T>(path: string, body: unknown) =>
    request<T>(path, { method: 'PATCH', body: JSON.stringify(body) }),
  delete: <T>(path: string) => request<T>(path, { method: 'DELETE' }),
  upload: <T>(path: string, file: File) => {
    const form = new FormData();
    form.append('file', file);
    return request<T>(path, { method: 'POST', body: form });
  },
};
