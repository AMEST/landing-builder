import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

const subItemSchema = z.object({
  id: z.string(),
  label: z.string(),
  href: z.string(),
  target: z.enum(['_self', '_blank']),
});

const itemSchema = subItemSchema.extend({
  align: z.enum(['left', 'center', 'right']),
  children: z.array(subItemSchema),
});

export default {
  type: 'navbar',
  label: 'Навигация',
  icon: 'Menu',
  description: "Renders navigation and branding with optional sticky positioning.",
  responsive: "The menu collapses into a mobile menu at narrow widths.",
  references: {"brandImage": "media"},
  isContainer: false,
  defaultProps: {
    brandType: 'text',
    brandText: 'Название',
    brandImage: '',
    brandAlt: '',
    brandHref: '/',
    brandAlign: 'left',
    items: [
      { id: 'nav_home', label: 'Главная', href: '/', target: '_self', align: 'left', children: [] },
      {
        id: 'nav_services',
        label: 'Услуги',
        href: '#',
        target: '_self',
        align: 'left',
        children: [
          { id: 'nav_services_1', label: 'Услуга 1', href: '#', target: '_self' },
          { id: 'nav_services_2', label: 'Услуга 2', href: '#', target: '_self' },
        ],
      },
      { id: 'nav_contacts', label: 'Контакты', href: '#', target: '_self', align: 'right', children: [] },
    ],
    sticky: false,
    background: 'rgba(255,255,255,1)',
    blur: false,
    divider: true,
    fullWidth: true,
    maxWidth: '1200',
    padding: 'md',
    horizontalPadding: 'lg',
    textColor: '#111827',
    linkColor: '#374151',
    hoverColor: '#2563eb',
  },
  schema: z.object({
    brandType: z.enum(['none', 'text', 'image']),
    brandText: z.string(),
    brandImage: z.string(),
    brandAlt: z.string(),
    brandHref: z.string(),
    brandAlign: z.enum(['left', 'center', 'right']),
    items: z.array(itemSchema),
    sticky: z.boolean(),
    background: z.string(),
    blur: z.boolean(),
    divider: z.boolean(),
    fullWidth: z.boolean(),
    maxWidth: z.string().describe("Maximum navigation width in pixels."),
    padding: z.enum(['none', 'sm', 'md', 'lg']),
    horizontalPadding: z.enum(['none', 'sm', 'md', 'lg']),
    textColor: z.string(),
    linkColor: z.string(),
    hoverColor: z.string(),
  }),
} satisfies BlockContract;
