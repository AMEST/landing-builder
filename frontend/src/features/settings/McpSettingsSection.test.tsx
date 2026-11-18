// @vitest-environment jsdom
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { useAuth } from '../auth/store';
import { permissions } from '../../shared/permissions';
import { SettingsPage } from './SettingsPage';

const initial = { enabled: false, hasToken: false, revision: 0 };
const issued = { enabled: false, hasToken: true, ownerLogin: 'admin', revision: 1 };
const token = 'a'.repeat(43);
const writeText = vi.fn<[string], Promise<void>>();
const clipboard = Object.getOwnPropertyDescriptor(navigator, 'clipboard');

function show(role: 'admin' | 'editor') {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  useAuth.setState({ status: 'authenticated', user: {
    role, id: 'owner', login: 'admin', permissions: role === 'admin' ? [permissions.settings, permissions.mcp] : [permissions.pages],
  } });
  render(<QueryClientProvider client={client}><SettingsPage /></QueryClientProvider>);
  return client;
}

beforeEach(() => {
  writeText.mockReset().mockResolvedValue(undefined);
  Object.defineProperty(navigator, 'clipboard', { configurable: true, value: { writeText } });
  vi.stubGlobal('fetch', vi.fn(async (path: string, init?: RequestInit) => {
    if (path === '/api/settings/mcp/token' && init?.method === 'POST')
      return Response.json({ settings: issued, token });
    if (path === '/api/settings/mcp' && init?.method === 'PUT')
      return Response.json({ ...issued, enabled: true, revision: 2 });
    return Response.json(path === '/api/settings/mcp' ? initial : {});
  }));
});

afterEach(() => {
  cleanup();
  if (clipboard) Object.defineProperty(navigator, 'clipboard', clipboard);
  else Reflect.deleteProperty(navigator, 'clipboard');
  vi.unstubAllGlobals();
  useAuth.getState().clearSession();
});

describe('MCP settings', () => {
  it('keeps the generated token outside the settings cache and clears it on dismissal', async () => {
    const client = show('admin');
    fireEvent.click(await screen.findByRole('button', { name: 'Generate token' }));
    expect((await screen.findByLabelText(/Copy this token now/) as HTMLInputElement).value).toBe(token);
    expect(client.getQueryData(['settings', 'mcp'])).toEqual(issued);
    fireEvent.click(screen.getByRole('button', { name: 'Hide token' }));
    expect(screen.queryByDisplayValue(token)).toBeNull();
    fireEvent.click(screen.getByRole('checkbox', { name: 'Enable MCP' }));
    expect(await screen.findByRole('checkbox', { name: 'Enable MCP', checked: true })).toBeDefined();
    expect(screen.queryByDisplayValue(token)).toBeNull();
  });

  it('hides MCP settings and skips the request without MCP management permission', async () => {
    show('editor');
    await screen.findByRole('heading', { level: 2 });
    expect(screen.queryByRole('heading', { name: 'MCP' })).toBeNull();
    expect(fetch).not.toHaveBeenCalledWith('/api/settings/mcp', expect.anything());
  });

  it('copies the current endpoint in OpenCode 1 and 2 templates and the Codex config without embedding the issued token', async () => {
    show('admin');
    fireEvent.click(await screen.findByRole('button', { name: 'Generate token' }));
    await screen.findByDisplayValue(token);
    fireEvent.click(screen.getByText('Connect an agent'));

    const remote = {
      type: 'remote',
      url: `${window.location.origin}/mcp`,
      oauth: false,
      headers: { Authorization: 'Bearer {env:LANDING_BUILDER_MCP_TOKEN}' },
    };
    fireEvent.click(screen.getByRole('button', { name: 'Copy OpenCode' }));
    await screen.findByText('Copied');
    expect(JSON.parse(writeText.mock.calls[0][0])).toEqual({ mcp: { servers: { 'landing-builder': remote } } });

    fireEvent.change(screen.getByLabelText('OpenCode version'), { target: { value: '1' } });
    fireEvent.click(screen.getByRole('button', { name: 'Copy OpenCode' }));
    await screen.findByText('Copied');
    expect(JSON.parse(writeText.mock.calls[1][0])).toEqual({ mcp: { 'landing-builder': remote } });

    fireEvent.click(screen.getByRole('button', { name: 'Copy Codex CLI' }));
    await waitFor(() => expect(screen.getAllByText('Copied')).toHaveLength(2));
    expect(writeText.mock.calls[2][0]).toBe([
      '[mcp_servers.landing-builder]',
      `url = "${remote.url}"`,
      'bearer_token_env_var = "LANDING_BUILDER_MCP_TOKEN"',
    ].join('\n'));
    expect(writeText.mock.calls.flat().join('\n')).not.toContain(token);
  });

  it('selects the snippet for manual copying when clipboard access is unavailable', async () => {
    writeText.mockRejectedValueOnce(new Error('Clipboard unavailable'));
    show('admin');
    fireEvent.click(await screen.findByText('Connect an agent'));
    fireEvent.click(screen.getByRole('button', { name: 'Copy Token setup command' }));
    await screen.findByText(/Text selected/);
    const snippet = screen.getByRole<HTMLTextAreaElement>('textbox', { name: 'Token setup command' });
    expect(snippet.value).toContain('export LANDING_BUILDER_MCP_TOKEN');
    expect(document.activeElement).toBe(snippet);
    expect(snippet.selectionStart).toBe(0);
    expect(snippet.selectionEnd).toBe(snippet.value.length);
  });
});
