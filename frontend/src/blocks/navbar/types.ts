export type NavAlign = 'left' | 'center' | 'right';

export interface NavbarSubItem {
  id: string;
  label: string;
  href: string;
  target: '_self' | '_blank';
}

export interface NavbarItem extends NavbarSubItem {
  align: NavAlign;
  children: NavbarSubItem[];
}

export function uid(): string {
  return `nav_${Math.random().toString(36).slice(2, 9)}`;
}

function readAlign(value: unknown): NavAlign {
  return value === 'center' || value === 'right' ? value : 'left';
}

function readTarget(value: unknown): '_self' | '_blank' {
  return value === '_blank' ? '_blank' : '_self';
}

export function readSubItems(value: unknown): NavbarSubItem[] {
  if (!Array.isArray(value)) return [];
  const result: NavbarSubItem[] = [];
  for (const raw of value) {
    if (!raw || typeof raw !== 'object') continue;
    const item = raw as Record<string, unknown>;
    result.push({
      id: String(item.id ?? uid()),
      label: String(item.label ?? ''),
      href: String(item.href ?? ''),
      target: readTarget(item.target),
    });
  }
  return result;
}

export function readItems(value: unknown): NavbarItem[] {
  if (!Array.isArray(value)) return [];
  const result: NavbarItem[] = [];
  for (const raw of value) {
    if (!raw || typeof raw !== 'object') continue;
    const item = raw as Record<string, unknown>;
    result.push({
      id: String(item.id ?? uid()),
      label: String(item.label ?? ''),
      href: String(item.href ?? ''),
      target: readTarget(item.target),
      align: readAlign(item.align),
      children: readSubItems(item.children),
    });
  }
  return result;
}
