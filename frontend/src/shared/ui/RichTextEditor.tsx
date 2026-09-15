import { useEffect, useRef, useState } from 'react';
import { useEditor, EditorContent } from '@tiptap/react';
import StarterKit from '@tiptap/starter-kit';
import Link from '@tiptap/extension-link';
import { useT } from '../../i18n';

export function RichTextEditor({
  value,
  onChange,
  placeholder,
}: {
  value: string;
  onChange: (html: string) => void;
  placeholder?: string;
}) {
  const t = useT();
  const [linkOpen, setLinkOpen] = useState(false);
  const [linkHref, setLinkHref] = useState('');
  const [rawMode, setRawMode] = useState(false);
  const lastEmitted = useRef(value);

  const editor = useEditor({
    extensions: [
      StarterKit,
      Link.configure({ openOnClick: false }),
    ],
    content: value,
    editorProps: {
      attributes: {
        class: 'prose max-w-none min-h-[120px] rounded border border-gray-300 bg-white px-3 py-2 text-sm focus:outline-none focus:ring-1 focus:ring-blue-400',
        ...(placeholder ? { 'data-placeholder': placeholder } : {}),
      },
      handleClick: (view, _pos, event) => {
        if (event.button !== 0) return false;
        const target = event.target as HTMLElement | null;
        const link = target?.closest?.('a') ?? null;
        if (!link || !view.dom.contains(link)) return false;
        event.preventDefault();
        return false;
      },
      handleDoubleClick: (view, _pos, event) => {
        if (event.button !== 0) return false;
        const target = event.target as HTMLElement | null;
        const link = target?.closest?.('a') ?? null;
        if (!link || !view.dom.contains(link)) return false;
        const href = link.getAttribute('href') ?? '';
        if (href) window.open(href, '_blank');
        return true;
      },
    },
    onUpdate: ({ editor: e }) => {
      const html = e.getHTML();
      lastEmitted.current = html;
      if (html !== value) onChange(html);
    },
    onSelectionUpdate: ({ editor: e }) => {
      setLinkHref(String(e.getAttributes('link').href ?? ''));
    },
  });

  // Синхронизация внешних изменений (например, правка в модальном окне).
  useEffect(() => {
    if (editor && value !== lastEmitted.current) {
      lastEmitted.current = value;
      editor.commands.setContent(value, { emitUpdate: false });
    }
  }, [value, editor]);

  if (!editor) return null;

  const btn = (active: boolean, title: string, onClick: () => void, children: React.ReactNode) => (
    <button
      type="button"
      title={title}
      onClick={(e) => { e.preventDefault(); onClick(); }}
      className={`rounded px-2 py-1 text-xs font-semibold ${active ? 'bg-blue-100 text-blue-700' : 'text-gray-600 hover:bg-gray-200'}`}
    >
      {children}
    </button>
  );

  const openLinkPanel = () => {
    setLinkHref(String(editor.getAttributes('link').href ?? ''));
    setLinkOpen((open) => !open);
  };

  const applyLink = () => {
    const href = linkHref.trim();
    if (!href) return;
    if (editor.state.selection.empty && !editor.isActive('link')) {
      editor.chain().focus().insertContent({
        type: 'text',
        text: href,
        marks: [{ type: 'link', attrs: { href } }],
      }).run();
    } else {
      editor.chain().focus().extendMarkRange('link').setLink({ href }).run();
    }
    setLinkOpen(false);
  };

  const removeLink = () => {
    editor.chain().focus().extendMarkRange('link').unsetLink().run();
    setLinkOpen(false);
  };

  const toggleRawMode = () => {
    if (rawMode) {
      editor.commands.setContent(value);
    }
    setRawMode((mode) => !mode);
  };

  return (
    <div className="space-y-1">
      <div className="flex flex-wrap items-center gap-0.5 rounded border border-gray-200 bg-gray-50 p-1">
        {!rawMode && (
          <>
            {btn(editor.isActive('bold'), t('richtext.bold'), () => editor.chain().focus().toggleBold().run(), 'B')}
            {btn(editor.isActive('italic'), t('richtext.italic'), () => editor.chain().focus().toggleItalic().run(), 'I')}
            {btn(editor.isActive('strike'), t('richtext.strike'), () => editor.chain().focus().toggleStrike().run(), 'S')}
            {btn(editor.isActive('link'), t('richtext.link'), openLinkPanel, t('richtext.link'))}
            <span className="mx-1 h-4 w-px bg-gray-300" />
            {btn(editor.isActive('heading', { level: 2 }), t('richtext.h2'), () => editor.chain().focus().toggleHeading({ level: 2 }).run(), 'H2')}
            {btn(editor.isActive('heading', { level: 3 }), t('richtext.h3'), () => editor.chain().focus().toggleHeading({ level: 3 }).run(), 'H3')}
            <span className="mx-1 h-4 w-px bg-gray-300" />
            {btn(editor.isActive('bulletList'), t('richtext.bulletList'), () => editor.chain().focus().toggleBulletList().run(), '•')}
            {btn(editor.isActive('orderedList'), t('richtext.orderedList'), () => editor.chain().focus().toggleOrderedList().run(), '1.')}
            {btn(editor.isActive('blockquote'), t('richtext.blockquote'), () => editor.chain().focus().toggleBlockquote().run(), '"')}
            {btn(editor.isActive('codeBlock'), t('richtext.code'), () => editor.chain().focus().toggleCodeBlock().run(), '</>')}
            <span className="mx-1 h-4 w-px bg-gray-300" />
            {btn(true, t('richtext.clearFormat'), () => editor.chain().focus().unsetAllMarks().clearNodes().run(), '×')}
            <span className="mx-1 h-4 w-px bg-gray-300" />
          </>
        )}
        {btn(rawMode, rawMode ? t('richtext.exitHtml') : t('richtext.htmlMode'), toggleRawMode, 'HTML')}
      </div>

      {!rawMode && linkOpen && (
        <div className="space-y-1 rounded border border-gray-200 bg-gray-50 p-2">
          <input
            type="text"
            className="w-full rounded border p-1.5 text-sm"
            placeholder={t('richtext.linkPlaceholder')}
            value={linkHref}
            onChange={(e) => setLinkHref(e.target.value)}
            onKeyDown={(e) => {
              if (e.key === 'Enter') {
                e.preventDefault();
                applyLink();
              }
            }}
          />
          <div className="flex gap-1">
            <button
              type="button"
              onClick={applyLink}
              className="rounded bg-blue-600 px-2 py-1 text-xs font-semibold text-white hover:bg-blue-700"
            >
              {t('richtext.apply')}
            </button>
            {editor.isActive('link') && (
              <button
                type="button"
                onClick={removeLink}
                className="rounded px-2 py-1 text-xs font-semibold text-red-600 hover:bg-red-50"
              >
                {t('richtext.removeLink')}
              </button>
            )}
          </div>
        </div>
      )}

      {rawMode ? (
        <textarea
          className="min-h-[120px] w-full rounded border border-gray-300 bg-white px-3 py-2 font-mono text-sm focus:outline-none focus:ring-1 focus:ring-blue-400"
          value={value}
          onChange={(e) => onChange(e.target.value)}
        />
      ) : (
        <EditorContent editor={editor} />
      )}
    </div>
  );
}