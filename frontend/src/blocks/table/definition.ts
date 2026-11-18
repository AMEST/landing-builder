import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'table',
  label: 'Таблица',
  icon: 'Table',
  description: "Displays tabular data, optionally with a header row.",
  responsive: "Wide tables scroll horizontally.",
  isContainer: false,
  defaultProps: {
    rows: [['']],
    header: true,
    border: true,
  },
  schema: z.object({
    rows: z.array(z.array(z.string())),
    header: z.boolean(),
    border: z.boolean(),
  }),
} satisfies BlockContract;
