import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'button',
  label: 'Кнопка',
  icon: 'MousePointerClick',
  description: "Renders a styled link as a button.",
  responsive: "The button follows the normal document flow.",
  isContainer: false,
  defaultProps: {
    label: 'Нажмите',
    href: '#',
    variant: 'primary',
    size: 'md',
    customColors: false,
    bgColor: '',
    textColor: '',
    borderColor: '',
    hoverBgColor: '',
  },
  schema: z.object({
    label: z.string().max(200),
    href: z.string(),
    variant: z.enum(['primary', 'secondary', 'outline']),
    size: z.enum(['sm', 'md', 'lg']),
    customColors: z.boolean(),
    bgColor: z.string(),
    textColor: z.string(),
    borderColor: z.string(),
    hoverBgColor: z.string(),
  }),
} satisfies BlockContract;
