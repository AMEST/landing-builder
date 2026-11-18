import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'feedback',
  label: 'Обратная связь',
  icon: 'MessagesSquare',
  description: "Displays a form for collecting submissions.",
  responsive: "The two-column layout stacks on narrow screens.",
  references: {"formId": "form"},
  isContainer: false,
  defaultProps: { formId: null, title: 'Оставьте заявку', layout: 'stack' },
  schema: z.object({
    formId: z.string().nullable(),
    title: z.string().max(200),
    layout: z.enum(['stack', 'two-columns']),
  }),
} satisfies BlockContract;
