import { useCallback } from 'react';
import { create } from 'zustand';
import land from './land.json';

export type TKey = keyof typeof land.translations.en;

export const languages: string[] = Object.keys(land.languages);
export const defaultLanguage: string = languages[0] ?? 'en';

const en: Record<TKey, string> = land.translations.en;
const ru: Record<TKey, string> = land.translations.ru;
const dictionaries: Record<string, Record<TKey, string>> = { en, ru };

interface I18nState {
  language: string;
  setLanguage: (language: string) => void;
}

export const useI18n = create<I18nState>((set) => ({
  language: defaultLanguage,
  setLanguage: (language) =>
    set({ language: languages.includes(language) ? language : defaultLanguage }),
}));

export function translate(
  language: string,
  key: TKey,
  params?: Record<string, string | number>,
): string {
  const dict = dictionaries[language] ?? en;
  const value = dict[key] ?? en[key] ?? key;
  if (!params) return value;
  return value.replace(/\{(\w+)\}/g, (match, name: string) =>
    name in params ? String(params[name]) : match,
  );
}

export function t(key: TKey, params?: Record<string, string | number>): string {
  return translate(useI18n.getState().language, key, params);
}

export function useT(): (key: TKey, params?: Record<string, string | number>) => string {
  const language = useI18n((s) => s.language);
  return useCallback((key, params) => translate(language, key, params), [language]);
}

export function blockLabel(
  translateFn: (key: TKey, params?: Record<string, string | number>) => string,
  type: string,
  fallback: string,
): string {
  const key = `blocks.${type}`;
  return key in en ? translateFn(key as TKey) : fallback;
}