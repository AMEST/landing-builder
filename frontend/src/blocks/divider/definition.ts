import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'divider',
  label: 'Разделитель',
  icon: 'Minus',
  description: "Separates adjacent content with a horizontal rule.",
  responsive: "The rule fills its container width.",
  isContainer: false,
  defaultProps: { style: 'solid', color: '#e5e7eb' },
  schema: z.object({
    style: z.enum(['solid', 'dashed', 'dotted']),
    color: z.string(),
  }),
} satisfies BlockContract;
