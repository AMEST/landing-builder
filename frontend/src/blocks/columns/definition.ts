import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'columns',
  label: 'Колонки',
  icon: 'Columns2',
  description: "Places children in a responsive grid.",
  responsive: "Children stack in one column below the md breakpoint.",
  isContainer: true,
  defaultProps: { gap: 24, ratio: 'equal', columns: 2 },
  schema: z.object({
    gap: z.number().describe("Grid gap in pixels."),
    ratio: z.enum(['equal', '50/50', '30/70', '70/30']),
    columns: z.number().min(2).max(6).describe("Number of columns when ratio is equal."),
  }),
} satisfies BlockContract;
