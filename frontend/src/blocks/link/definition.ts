import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'link',
  label: 'Ссылка',
  icon: 'Link2',
  description: "Renders a text link.",
  responsive: "The text wraps within its container.",
  isContainer: false,
  defaultProps: { label: 'Подробнее', href: '#', target: '_self', color: '#2563eb', underline: 'underline', align: 'left' },
  schema: z.object({
    label: z.string().max(200),
    href: z.string(),
    target: z.enum(['_self', '_blank']),
    color: z.string(),
    underline: z.enum(['underline', 'none']),
    align: z.enum(['left', 'center', 'right']),
  }),
} satisfies BlockContract;
