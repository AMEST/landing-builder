import { useRef, useState } from 'react';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useT } from '../../i18n';
import { api, ApiError } from '../../shared/api';
import { McpConnectionGuide } from './McpConnectionGuide';

interface McpSettings {
  enabled: boolean;
  hasToken: boolean;
  ownerUserId: string | null;
  ownerLogin: string | null;
  tokenCreatedAt: string | null;
  revision: number;
}

interface McpTokenResult {
  settings: McpSettings;
  token: string | null;
}

const key = ['settings', 'mcp'];
const path = '/settings/mcp';
const buttonClass = 'rounded border px-3 py-1.5 text-sm hover:bg-gray-50 disabled:opacity-50';

export function McpSettingsSection() {
  const t = useT();
  const client = useQueryClient();
  const { data, error: loadError } = useQuery({ queryKey: key, queryFn: () => api.get<McpSettings>(path) });
  const [busy, setBusy] = useState(false);
  const [showInput, setShowInput] = useState(false);
  const [generated, setGenerated] = useState<string | null>(null);
  const [error, setError] = useState('');
  const input = useRef<HTMLInputElement>(null);
  const serverUrl = `${window.location.origin}/mcp`;

  async function change(action: 'toggle' | 'generate' | 'manual' | 'revoke') {
    if (!data || busy) return;
    const expectedRevision = data.revision;
    const token = action === 'manual' ? input.current?.value ?? '' : undefined;
    if (input.current) input.current.value = '';
    setBusy(true);
    setGenerated(null);
    setError('');

    try {
      await client.cancelQueries({ queryKey: key });
      if (action === 'toggle') {
        client.setQueryData(key, await api.put<McpSettings>(path, { enabled: !data.enabled, expectedRevision }));
      } else if (action === 'revoke') {
        client.setQueryData(key, await api.delete<McpSettings>(`${path}/token?expectedRevision=${expectedRevision}`));
      } else {
        const result = await api.post<McpTokenResult>(path + '/token', { expectedRevision, token });
        client.setQueryData(key, result.settings);
        setGenerated(result.token);
        setShowInput(false);
      }
    } catch (err) {
      setError(err instanceof ApiError ? err.message : t('settings.saveError'));
      if (err instanceof ApiError && err.code === 'version_conflict')
        await client.invalidateQueries({ queryKey: key });
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="mt-8 border-t pt-6" aria-labelledby="mcp-settings-title">
      <h3 id="mcp-settings-title" className="text-lg font-semibold">MCP</h3>
      <p className="mt-1 text-sm text-gray-500">{t('mcp.connect')}</p>
      <code className="mt-1 block break-all text-sm">{serverUrl}</code>
      {loadError && <p role="alert" className="mt-3 text-sm text-red-600">{loadError.message}</p>}
      {data && (
        <>
          <label className="mt-4 flex items-center gap-2 text-sm">
            <input type="checkbox" checked={data.enabled} disabled={busy} onChange={() => void change('toggle')} />
            {t('mcp.enabled')}
          </label>
          <p className="mt-2 text-sm text-gray-600">
            {data.hasToken ? t('mcp.owner', {
              owner: data.ownerLogin ?? data.ownerUserId ?? '—',
              date: data.tokenCreatedAt ? new Date(data.tokenCreatedAt).toLocaleString() : '—',
            }) : t('mcp.noToken')}
          </p>
          <div className="mt-3 flex flex-wrap gap-2">
            <button type="button" className={buttonClass} disabled={busy} onClick={() => {
              if (!data.hasToken || window.confirm(t('mcp.confirmReplace'))) void change('generate');
            }}>
              {t(data.hasToken ? 'mcp.replace' : 'mcp.generate')}
            </button>
            <button type="button" className={buttonClass} disabled={busy}
              onClick={() => setShowInput(value => !value)}>{t('mcp.manual')}</button>
            {data.hasToken && <button type="button" className={buttonClass + ' text-red-700'} disabled={busy} onClick={() => {
              if (window.confirm(t('mcp.confirmRevoke'))) void change('revoke');
            }}>{t('mcp.revoke')}</button>}
          </div>
        </>
      )}
      {showInput && (
        <form className="mt-3" onSubmit={event => {
          event.preventDefault();
          if (!data?.hasToken || window.confirm(t('mcp.confirmReplace'))) void change('manual');
        }}>
          <label className="block text-sm">
            {t('mcp.manualHint')}
            <input ref={input} type="password" required minLength={32} maxLength={256} autoComplete="new-password"
              className="mt-1 block w-full rounded border px-2 py-1.5 font-mono" />
          </label>
          <button className={buttonClass + ' mt-2'} disabled={busy}>{t('common.save')}</button>
        </form>
      )}
      {generated && (
        <div className="mt-3 rounded border border-blue-200 bg-blue-50 p-3">
          <label className="block text-sm">
            {t('mcp.copyNow')}
            <input className="mt-2 w-full rounded border px-2 py-1.5 font-mono"
              readOnly value={generated} onFocus={event => event.currentTarget.select()} />
          </label>
          <button type="button" className={buttonClass + ' mt-2'} onClick={() => setGenerated(null)}>{t('mcp.dismiss')}</button>
        </div>
      )}
      {error && <p role="alert" className="mt-3 text-sm text-red-600">{error}</p>}
      <McpConnectionGuide url={serverUrl} />
    </section>
  );
}
