import { useState } from 'react';
import type { BlockEditorProps } from '../../shared/blocks/types';
import { ColorField } from '../../shared/ui/ColorField';
import { MediaPickerModal } from '../../features/media/MediaPickerModal';
import { useT } from '../../i18n';
import { readItems, uid, type NavAlign, type NavbarItem, type NavbarSubItem } from './types';

export function NavbarEditor({ block, onChange }: BlockEditorProps) {
  const t = useT();
  const props = block.props;
  const [pickerOpen, setPickerOpen] = useState(false);

  const items = readItems(props.items);
  const brandType = String(props.brandType ?? 'text');
  const brandAlign = String(props.brandAlign ?? 'left');
  const fullWidth = props.fullWidth !== false;
  const sticky = Boolean(props.sticky);
  const blur = Boolean(props.blur);
  const divider = props.divider !== false;

  const patch = (p: Record<string, unknown>) => onChange({ ...props, ...p });
  const setItems = (next: NavbarItem[]) => patch({ items: next });

  const updateItem = (id: string, p: Partial<NavbarItem>) =>
    setItems(items.map((it) => (it.id === id ? { ...it, ...p } : it)));

  const moveItem = (index: number, dir: -1 | 1) => {
    const target = index + dir;
    if (target < 0 || target >= items.length) return;
    const next = [...items];
    [next[index], next[target]] = [next[target], next[index]];
    setItems(next);
  };

  const updateSub = (itemId: string, subId: string, p: Partial<NavbarSubItem>) => {
    const item = items.find((it) => it.id === itemId);
    if (!item) return;
    updateItem(itemId, { children: item.children.map((s) => (s.id === subId ? { ...s, ...p } : s)) });
  };

  const moveSub = (itemId: string, index: number, dir: -1 | 1) => {
    const item = items.find((it) => it.id === itemId);
    if (!item) return;
    const target = index + dir;
    if (target < 0 || target >= item.children.length) return;
    const next = [...item.children];
    [next[index], next[target]] = [next[target], next[index]];
    updateItem(itemId, { children: next });
  };

  return (
    <div className="space-y-5">
      <section className="space-y-3">
        <h4 className="text-xs font-semibold uppercase tracking-wide text-gray-500">{t('navbarEditor.brand')}</h4>
        <SelectField
          label={t('navbarEditor.brandType')}
          value={brandType}
          onChange={(v) => patch({ brandType: v })}
          options={[
            { value: 'none', label: t('navbarEditor.brandType.none') },
            { value: 'text', label: t('navbarEditor.brandType.text') },
            { value: 'image', label: t('navbarEditor.brandType.image') },
          ]}
        />
        {brandType === 'text' && (
          <TextField
            label={t('navbarEditor.brandText')}
            value={String(props.brandText ?? '')}
            onChange={(v) => patch({ brandText: v })}
          />
        )}
        {brandType === 'image' && (
          <>
            <div className="flex gap-2">
              <div className="min-w-0 flex-1">
                <TextField
                  label={t('navbarEditor.brandImage')}
                  value={String(props.brandImage ?? '')}
                  placeholder="/api/media/..."
                  onChange={(v) => patch({ brandImage: v })}
                />
              </div>
              <button
                type="button"
                onClick={() => setPickerOpen(true)}
                className="mt-6 shrink-0 rounded bg-gray-100 px-3 py-2 text-sm hover:bg-gray-200"
              >
                {t('imageEditor.choose')}
              </button>
            </div>
            <TextField
              label={t('navbarEditor.brandAlt')}
              value={String(props.brandAlt ?? '')}
              onChange={(v) => patch({ brandAlt: v })}
            />
          </>
        )}
        {brandType !== 'none' && (
          <>
            <TextField
              label={t('navbarEditor.brandHref')}
              value={String(props.brandHref ?? '')}
              placeholder="/"
              onChange={(v) => patch({ brandHref: v })}
            />
            <AlignSelect
              label={t('navbarEditor.brandAlign')}
              value={brandAlign}
              onChange={(v) => patch({ brandAlign: v })}
            />
          </>
        )}
      </section>

      <section className="space-y-2">
        <h4 className="text-xs font-semibold uppercase tracking-wide text-gray-500">{t('navbarEditor.items')}</h4>
        {items.map((item, index) => (
          <NavItemCard
            key={item.id}
            item={item}
            index={index}
            count={items.length}
            onUpdate={(p) => updateItem(item.id, p)}
            onRemove={() => setItems(items.filter((it) => it.id !== item.id))}
            onMove={(dir) => moveItem(index, dir)}
            onAddSub={() =>
              updateItem(item.id, {
                children: [...item.children, { id: uid(), label: t('navbarEditor.newSubitem'), href: '#', target: '_self' }],
              })
            }
            onUpdateSub={(subId, p) => updateSub(item.id, subId, p)}
            onRemoveSub={(subId) => updateItem(item.id, { children: item.children.filter((s) => s.id !== subId) })}
            onMoveSub={(i, dir) => moveSub(item.id, i, dir)}
          />
        ))}
        <button
          type="button"
          onClick={() =>
            setItems([...items, { id: uid(), label: t('navbarEditor.newItem'), href: '#', target: '_self', align: 'left', children: [] }])
          }
          className="w-full rounded border border-dashed border-gray-300 py-2 text-sm text-gray-600 hover:border-blue-400 hover:text-blue-600"
        >
          + {t('navbarEditor.addItem')}
        </button>
      </section>

      <section className="space-y-3">
        <h4 className="text-xs font-semibold uppercase tracking-wide text-gray-500">{t('navbarEditor.layout')}</h4>
        <CheckBox label={t('navbarEditor.sticky')} checked={sticky} onChange={(v) => patch({ sticky: v })} />
        <CheckBox label={t('navbarEditor.fullWidth')} checked={fullWidth} onChange={(v) => patch({ fullWidth: v })} />
        {!fullWidth && (
          <TextField
            type="number"
            label={t('sectionEditor.maxWidth')}
            value={String(props.maxWidth ?? '1200')}
            onChange={(v) => patch({ maxWidth: v })}
          />
        )}
        <PaddingSelect label={t('sectionEditor.paddingY')} value={String(props.padding ?? 'md')} onChange={(v) => patch({ padding: v })} />
        <PaddingSelect
          label={t('sectionEditor.paddingX')}
          value={String(props.horizontalPadding ?? 'md')}
          onChange={(v) => patch({ horizontalPadding: v })}
        />
        <div>
          <span className="text-sm">{t('sectionEditor.background')}</span>
          <ColorField value={String(props.background ?? 'rgba(255,255,255,1)')} onChange={(v) => patch({ background: v })} />
        </div>
        <CheckBox label={t('navbarEditor.blur')} checked={blur} onChange={(v) => patch({ blur: v })} />
        <CheckBox label={t('navbarEditor.divider')} checked={divider} onChange={(v) => patch({ divider: v })} />
        <div>
          <span className="text-sm">{t('navbarEditor.brandColor')}</span>
          <ColorField value={String(props.textColor ?? '#111827')} onChange={(v) => patch({ textColor: v })} />
        </div>
        <div>
          <span className="text-sm">{t('navbarEditor.linkColor')}</span>
          <ColorField value={String(props.linkColor ?? '#374151')} onChange={(v) => patch({ linkColor: v })} />
        </div>
        <div>
          <span className="text-sm">{t('navbarEditor.hoverColor')}</span>
          <ColorField value={String(props.hoverColor ?? '#2563eb')} onChange={(v) => patch({ hoverColor: v })} />
        </div>
      </section>

      {pickerOpen && (
        <MediaPickerModal
          onClose={() => setPickerOpen(false)}
          onSelect={(url) => {
            patch({ brandImage: url });
            setPickerOpen(false);
          }}
        />
      )}
    </div>
  );
}

function NavItemCard({
  item, index, count, onUpdate, onRemove, onMove, onAddSub, onUpdateSub, onRemoveSub, onMoveSub,
}: {
  item: NavbarItem;
  index: number;
  count: number;
  onUpdate: (p: Partial<NavbarItem>) => void;
  onRemove: () => void;
  onMove: (dir: -1 | 1) => void;
  onAddSub: () => void;
  onUpdateSub: (subId: string, p: Partial<NavbarSubItem>) => void;
  onRemoveSub: (subId: string) => void;
  onMoveSub: (index: number, dir: -1 | 1) => void;
}) {
  const t = useT();
  const [expanded, setExpanded] = useState(false);

  return (
    <div className="rounded border border-gray-200 bg-white p-2">
      <div className="mb-2 flex items-center justify-between gap-1">
        <span className="truncate text-xs font-medium text-gray-600">{item.label || '—'}</span>
        <div className="flex shrink-0 items-center gap-0.5">
          <IconButton title={t('navbarEditor.moveUp')} disabled={index === 0} onClick={() => onMove(-1)}>↑</IconButton>
          <IconButton title={t('navbarEditor.moveDown')} disabled={index === count - 1} onClick={() => onMove(1)}>↓</IconButton>
          <IconButton title={t('navbarEditor.removeItem')} danger onClick={onRemove}>✕</IconButton>
        </div>
      </div>

      <div className="space-y-2">
        <TextField label={t('navbarEditor.itemLabel')} value={item.label} onChange={(v) => onUpdate({ label: v })} />
        <TextField label={t('navbarEditor.itemHref')} value={item.href} onChange={(v) => onUpdate({ href: v })} />
        <TargetSelect value={item.target} onChange={(v) => onUpdate({ target: v })} />
        <AlignSelect label={t('navbarEditor.itemAlign')} value={item.align} onChange={(v) => onUpdate({ align: v })} />
      </div>

      <div className="mt-2">
        <button
          type="button"
          onClick={() => setExpanded((v) => !v)}
          className="text-xs font-medium text-blue-600 hover:text-blue-700"
        >
          {t('navbarEditor.subitems')} ({item.children.length}) {expanded ? '▾' : '▸'}
        </button>
        {expanded && (
          <div className="mt-2 space-y-2 border-l-2 border-gray-100 pl-2">
            {item.children.map((sub, si) => (
              <div key={sub.id} className="rounded bg-gray-50 p-2">
                <div className="mb-1 flex items-center justify-between gap-1">
                  <span className="truncate text-xs text-gray-500">{sub.label || '—'}</span>
                  <div className="flex shrink-0 items-center gap-0.5">
                    <IconButton title={t('navbarEditor.moveUp')} disabled={si === 0} onClick={() => onMoveSub(si, -1)}>↑</IconButton>
                    <IconButton title={t('navbarEditor.moveDown')} disabled={si === item.children.length - 1} onClick={() => onMoveSub(si, 1)}>↓</IconButton>
                    <IconButton title={t('navbarEditor.removeItem')} danger onClick={() => onRemoveSub(sub.id)}>✕</IconButton>
                  </div>
                </div>
                <div className="space-y-2">
                  <TextField label={t('navbarEditor.itemLabel')} value={sub.label} onChange={(v) => onUpdateSub(sub.id, { label: v })} />
                  <TextField label={t('navbarEditor.itemHref')} value={sub.href} onChange={(v) => onUpdateSub(sub.id, { href: v })} />
                  <TargetSelect value={sub.target} onChange={(v) => onUpdateSub(sub.id, { target: v })} />
                </div>
              </div>
            ))}
            <button
              type="button"
              onClick={onAddSub}
              className="w-full rounded border border-dashed border-gray-300 py-1.5 text-xs text-gray-500 hover:border-blue-400 hover:text-blue-600"
            >
              + {t('navbarEditor.addSubitem')}
            </button>
          </div>
        )}
      </div>
    </div>
  );
}

function TextField({
  label, value, onChange, type = 'text', placeholder,
}: {
  label: string;
  value: string;
  onChange: (v: string) => void;
  type?: string;
  placeholder?: string;
}) {
  return (
    <label className="block">
      <span className="text-sm">{label}</span>
      <input
        type={type}
        className="mt-1 w-full rounded border p-2 text-sm"
        value={value}
        placeholder={placeholder}
        onChange={(e) => onChange(e.target.value)}
      />
    </label>
  );
}

function SelectField({
  label, value, options, onChange,
}: {
  label: string;
  value: string;
  options: { value: string; label: string }[];
  onChange: (v: string) => void;
}) {
  return (
    <label className="block">
      <span className="text-sm">{label}</span>
      <select className="mt-1 w-full rounded border p-2 text-sm" value={value} onChange={(e) => onChange(e.target.value)}>
        {options.map((o) => (
          <option key={o.value} value={o.value}>{o.label}</option>
        ))}
      </select>
    </label>
  );
}

function AlignSelect({ label, value, onChange }: { label: string; value: string; onChange: (v: NavAlign) => void }) {
  const t = useT();
  return (
    <SelectField
      label={label}
      value={value}
      onChange={(v) => onChange(v as NavAlign)}
      options={[
        { value: 'left', label: t('blockEditor.align.left') },
        { value: 'center', label: t('blockEditor.align.center') },
        { value: 'right', label: t('blockEditor.align.right') },
      ]}
    />
  );
}

function TargetSelect({ value, onChange }: { value: string; onChange: (v: '_self' | '_blank') => void }) {
  const t = useT();
  return (
    <SelectField
      label={t('linkEditor.openIn')}
      value={value}
      onChange={(v) => onChange(v as '_self' | '_blank')}
      options={[
        { value: '_self', label: t('linkEditor.openSelf') },
        { value: '_blank', label: t('linkEditor.openBlank') },
      ]}
    />
  );
}

function PaddingSelect({ label, value, onChange }: { label: string; value: string; onChange: (v: string) => void }) {
  const t = useT();
  return (
    <SelectField
      label={label}
      value={value}
      onChange={onChange}
      options={[
        { value: 'none', label: t('sectionEditor.padding.none') },
        { value: 'sm', label: t('sectionEditor.padding.sm') },
        { value: 'md', label: t('sectionEditor.padding.md') },
        { value: 'lg', label: t('sectionEditor.padding.lg') },
      ]}
    />
  );
}

function CheckBox({ label, checked, onChange }: { label: string; checked: boolean; onChange: (v: boolean) => void }) {
  return (
    <label className="flex items-center gap-2 text-sm">
      <input type="checkbox" checked={checked} onChange={(e) => onChange(e.target.checked)} />
      {label}
    </label>
  );
}

function IconButton({
  children, title, onClick, disabled, danger,
}: {
  children: React.ReactNode;
  title: string;
  onClick: () => void;
  disabled?: boolean;
  danger?: boolean;
}) {
  return (
    <button
      type="button"
      title={title}
      disabled={disabled}
      onClick={onClick}
      className={`px-1 text-xs disabled:opacity-30 ${danger ? 'text-red-500 hover:bg-red-50' : 'text-gray-500 hover:bg-gray-100'}`}
    >
      {children}
    </button>
  );
}
