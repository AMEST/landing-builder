import { useEffect, useLayoutEffect, useRef, useState, type CSSProperties, type ReactNode } from 'react';
import type { BlockRenderProps } from '../../shared/blocks/types';
import { useT } from '../../i18n';
import { readItems, type NavAlign, type NavbarItem, type NavbarSubItem } from './types';

const paddingYClass: Record<string, string> = {
  none: 'py-0',
  sm: 'py-2',
  md: 'py-3',
  lg: 'py-5',
};

const paddingXClass: Record<string, string> = {
  none: 'px-0',
  sm: 'px-4',
  md: 'px-6',
  lg: 'px-10',
};

const zoneClass: Record<NavAlign, string> = {
  left: 'justify-start',
  center: 'justify-center',
  right: 'justify-end',
};

type NavStyle = CSSProperties & {
  '--nav-link': string;
  '--nav-link-hover': string;
};

function ExternalAnchor({ item, className, children }: { item: NavbarSubItem; className: string; children: ReactNode }) {
  return (
    <a
      href={item.href || '#'}
      target={item.target}
      rel={item.target === '_blank' ? 'noopener noreferrer' : undefined}
      className={className}
    >
      {children}
    </a>
  );
}

export function NavbarRenderer({ props, editing = false }: BlockRenderProps) {
  const t = useT();
  const [mobileOpen, setMobileOpen] = useState(false);
  const [openSub, setOpenSub] = useState<string | null>(null);

  const brandType = String(props.brandType ?? 'text');
  const brandText = String(props.brandText ?? '');
  const brandImage = String(props.brandImage ?? '');
  const brandAlt = String(props.brandAlt ?? '');
  const brandHref = String(props.brandHref ?? '');
  const brandAlign = (['left', 'center', 'right'].includes(String(props.brandAlign))
    ? String(props.brandAlign)
    : 'left') as NavAlign;

  const sticky = Boolean(props.sticky) && !editing;
  const blur = Boolean(props.blur);
  const divider = props.divider !== false;
  const fullWidth = props.fullWidth !== false;
  const maxWidth = String(props.maxWidth ?? '1200');
  const paddingY = paddingYClass[String(props.padding ?? 'md')] ?? 'py-3';
  const paddingX = paddingXClass[String(props.horizontalPadding ?? 'md')] ?? 'px-6';
  const background = String(props.background ?? 'rgba(255,255,255,1)');
  const textColor = String(props.textColor ?? '#111827');
  const linkColor = String(props.linkColor ?? '#374151');
  const hoverColor = String(props.hoverColor ?? '#2563eb');

  const items = readItems(props.items);

  const [pinned, setPinned] = useState(false);
  const [navHeight, setNavHeight] = useState(0);
  const anchorRef = useRef<HTMLDivElement>(null);
  const navRef = useRef<HTMLElement>(null);

  // "Приклеивание" к верху при прокрутке реализовано через position: fixed + якорь-распорку,
  // а не через position: sticky: sticky ограничен родительским блоком, поэтому не работает,
  // если навигация вложена в короткую секцию (или в обёртку редактора).
  useEffect(() => {
    if (!sticky) {
      setPinned(false);
      return;
    }
    const anchor = anchorRef.current;
    if (!anchor) return;
    let raf = 0;
    const update = () => {
      raf = 0;
      setPinned(anchor.getBoundingClientRect().top < 0);
    };
    const schedule = () => {
      if (!raf) raf = requestAnimationFrame(update);
    };
    update();
    window.addEventListener('scroll', schedule, { passive: true });
    window.addEventListener('resize', schedule);
    return () => {
      window.removeEventListener('scroll', schedule);
      window.removeEventListener('resize', schedule);
      if (raf) cancelAnimationFrame(raf);
    };
  }, [sticky]);

  useLayoutEffect(() => {
    if (!sticky) return;
    const el = navRef.current;
    if (!el) return;
    const update = () => setNavHeight(el.offsetHeight);
    update();
    if (typeof ResizeObserver === 'undefined') return;
    const observer = new ResizeObserver(update);
    observer.observe(el);
    return () => observer.disconnect();
  }, [sticky, mobileOpen]);

  const navStyle: NavStyle = {
    background,
    backdropFilter: blur ? 'blur(12px)' : undefined,
    WebkitBackdropFilter: blur ? 'blur(12px)' : undefined,
    borderBottom: divider ? '1px solid rgba(17, 24, 39, 0.1)' : undefined,
    maxWidth: fullWidth ? undefined : `${maxWidth}px`,
    marginInline: fullWidth ? undefined : 'auto',
    '--nav-link': linkColor,
    '--nav-link-hover': hoverColor,
  };

  const fixedStyle: NavStyle = {
    ...navStyle,
    position: 'fixed',
    top: 0,
    left: 0,
    right: 0,
    zIndex: 50,
  };

  const brandNode = (() => {
    if (brandType === 'none') return null;
    const inner = brandType === 'image'
      ? (brandImage ? <img src={brandImage} alt={brandAlt} className="h-8 w-auto max-w-[200px] object-contain" /> : null)
      : (brandText ? <span className="text-lg font-semibold" style={{ color: textColor }}>{brandText}</span> : null);
    if (!inner) return null;
    if (!brandHref) return <span className="shrink-0">{inner}</span>;
    return (
      <a href={brandHref} className="shrink-0" aria-label={brandAlt || brandText || undefined}>
        {inner}
      </a>
    );
  })();

  const renderZone = (align: NavAlign) => {
    const zoneItems = items.filter((item) => item.align === align);
    const hasBrand = brandNode !== null && brandAlign === align;
    if (zoneItems.length === 0 && !hasBrand) return <div />;
    return (
      <div className={`flex items-center gap-6 ${zoneClass[align]}`}>
        {hasBrand && brandNode}
        {zoneItems.map((item) => (
          <DesktopItem key={item.id} item={item} />
        ))}
      </div>
    );
  };

  const nav = (
    <nav ref={navRef} style={pinned ? fixedStyle : navStyle}>
      <div className={`${paddingY} ${paddingX}`}>
          <div className="hidden w-full grid-cols-[1fr_auto_1fr] items-center gap-4 md:grid">
            {renderZone('left')}
            {renderZone('center')}
            {renderZone('right')}
          </div>

          <div className="flex w-full items-center justify-between md:hidden">
            {brandNode ?? <span />}
            <button
              type="button"
              onClick={() => setMobileOpen((v) => !v)}
              aria-expanded={mobileOpen}
              aria-label={mobileOpen ? t('navbarRenderer.closeMenu') : t('navbarRenderer.openMenu')}
              className="rounded p-2 text-gray-600 hover:bg-black/5"
              style={{ color: textColor }}
            >
              <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round">
                {mobileOpen ? (
                  <>
                    <line x1="6" y1="6" x2="18" y2="18" />
                    <line x1="6" y1="18" x2="18" y2="6" />
                  </>
                ) : (
                  <>
                    <line x1="3" y1="6" x2="21" y2="6" />
                    <line x1="3" y1="12" x2="21" y2="12" />
                    <line x1="3" y1="18" x2="21" y2="18" />
                  </>
                )}
              </svg>
            </button>
          </div>

          {mobileOpen && (
            <div className="mt-2 border-t border-black/5 pt-1 md:hidden">
              {items.length === 0 && <p className="py-2 text-sm text-gray-400">—</p>}
              {items.map((item) => (
                <div key={item.id} className="border-b border-black/5 last:border-b-0">
                  <div className="flex items-center justify-between">
                    <ExternalAnchor
                      item={item}
                      className="block flex-1 py-2 text-sm font-medium"
                    >
                      <span style={{ color: linkColor }}>{item.label}</span>
                    </ExternalAnchor>
                    {item.children.length > 0 && (
                      <button
                        type="button"
                        onClick={() => setOpenSub((v) => (v === item.id ? null : item.id))}
                        aria-expanded={openSub === item.id}
                        className="p-2 text-xs text-gray-500"
                      >
                        ▾
                      </button>
                    )}
                  </div>
                  {openSub === item.id && (
                    <div className="pb-1">
                      {item.children.map((sub) => (
                        <ExternalAnchor
                          key={sub.id}
                          item={sub}
                          className="block py-1.5 pl-3 text-sm text-gray-600 hover:text-gray-900"
                        >
                          {sub.label}
                        </ExternalAnchor>
                      ))}
                    </div>
                  )}
                </div>
              ))}
            </div>
          )}
        </div>
    </nav>
  );

  if (!sticky) return nav;

  return (
    <div ref={anchorRef} style={pinned ? { height: navHeight } : undefined}>
      {nav}
    </div>
  );
}

function DesktopItem({ item }: { item: NavbarItem }) {
  const hasChildren = item.children.length > 0;
  return (
    <div className="group relative">
      <ExternalAnchor
        item={item}
        className="inline-flex items-center gap-1 py-1 text-sm font-medium text-[color:var(--nav-link)] transition-colors hover:text-[color:var(--nav-link-hover)]"
      >
        {item.label}
        {hasChildren && <span aria-hidden className="text-[10px]">▾</span>}
      </ExternalAnchor>
      {hasChildren && (
        <div className="invisible absolute left-0 top-full z-50 min-w-[180px] translate-y-1 rounded-lg border border-black/10 bg-white p-1 opacity-0 shadow-lg transition group-hover:visible group-hover:translate-y-0 group-hover:opacity-100 group-focus-within:visible group-focus-within:translate-y-0 group-focus-within:opacity-100">
          {item.children.map((sub) => (
            <ExternalAnchor
              key={sub.id}
              item={sub}
              className="block rounded px-3 py-2 text-sm text-gray-700 hover:bg-gray-100 hover:text-gray-900"
            >
              {sub.label}
            </ExternalAnchor>
          ))}
        </div>
      )}
    </div>
  );
}
