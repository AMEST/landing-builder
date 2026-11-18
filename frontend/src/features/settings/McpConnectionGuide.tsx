import { useRef, useState } from 'react';
import { useT } from '../../i18n';

const tokenVariable = 'LANDING_BUILDER_MCP_TOKEN';
const tokenCommand = `printf 'MCP token: '; IFS= read -r -s ${tokenVariable} && export ${tokenVariable}; printf '\\n'`;
const serverName = 'landing-builder';

export function McpConnectionGuide({ url }: { url: string }) {
  const t = useT();
  const [openCodeVersion, setOpenCodeVersion] = useState('2');
  const nativeOpenCode = openCodeVersion === '2';
  const openCodeServers = {
    [serverName]: {
      type: 'remote',
      url,
      oauth: false,
      headers: { Authorization: `Bearer {env:${tokenVariable}}` },
    },
  };
  const openCodeConfig = JSON.stringify({ mcp: nativeOpenCode ? { servers: openCodeServers } : openCodeServers }, null, 2);
  const codexConfig = [
    `[mcp_servers.${serverName}]`,
    `url = ${JSON.stringify(url)}`,
    `bearer_token_env_var = "${tokenVariable}"`,
  ].join('\n');

  return (
    <details className="mt-4 rounded-lg border">
      <summary className="cursor-pointer px-4 py-3 text-sm font-medium">{t('mcp.guide.title')}</summary>
      <div className="space-y-5 border-t px-4 py-4">
        <div>
          <p className="mb-2 text-sm text-gray-600">{t('mcp.guide.tokenSetup')}</p>
          <CopyableSnippet title={t('mcp.guide.tokenCommand')} value={tokenCommand} />
        </div>

        <div>
          <div className="flex flex-wrap items-center justify-between gap-2">
            <h4 className="text-sm font-semibold">OpenCode</h4>
            <label className="flex items-center gap-2 text-xs text-gray-600">
              {t('mcp.guide.openCodeVersion')}
              <select className="rounded border px-2 py-1 text-gray-900" value={openCodeVersion}
                onChange={event => setOpenCodeVersion(event.target.value)}>
                <option value="2">2.x</option>
                <option value="1">1.x</option>
              </select>
            </label>
          </div>
          <p className="my-2 text-sm text-gray-600">
            {t('mcp.guide.openCodeConfig', { path: nativeOpenCode ? 'mcp.servers' : 'mcp' })}
          </p>
          <CopyableSnippet key={openCodeVersion} title="OpenCode" value={openCodeConfig} />
          <p className="mt-2 text-sm text-gray-600">{t('mcp.guide.openCodeCheck')}</p>
        </div>

        <div>
          <h4 className="text-sm font-semibold">Codex CLI</h4>
          <p className="my-2 text-sm text-gray-600">{t('mcp.guide.codexConfig')}</p>
          <CopyableSnippet title="Codex CLI" value={codexConfig} />
          <p className="mt-2 text-sm text-gray-600">{t('mcp.guide.codexCheck')}</p>
        </div>
      </div>
    </details>
  );
}

function CopyableSnippet({ title, value }: { title: string; value: string }) {
  const t = useT();
  const input = useRef<HTMLTextAreaElement>(null);
  const [feedback, setFeedback] = useState<'copied' | 'manualCopy' | null>(null);

  async function copy() {
    try {
      await navigator.clipboard.writeText(value);
      setFeedback('copied');
    } catch {
      input.current?.focus();
      input.current?.select();
      setFeedback('manualCopy');
    }
  }

  return (
    <div className="overflow-hidden rounded border bg-gray-50">
      <div className="flex flex-wrap items-center justify-end gap-2 border-b px-2 py-1.5">
        <span role="status" className="text-xs text-gray-600">
          {feedback === 'copied' && t('mcp.guide.copied')}
          {feedback === 'manualCopy' && t('mcp.guide.manualCopy')}
        </span>
        <button type="button" className="rounded border bg-white px-2 py-1 text-xs hover:bg-gray-100"
          aria-label={t('mcp.guide.copySnippet', { title })} onClick={() => void copy()}>
          {t('mcp.guide.copy')}
        </button>
      </div>
      <textarea ref={input} aria-label={title} readOnly spellCheck={false} wrap="off" value={value}
        rows={value.split('\n').length}
        className="block w-full resize-none bg-transparent p-2 font-mono text-xs text-gray-800" />
    </div>
  );
}
