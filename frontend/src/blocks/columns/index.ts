import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { ColumnsRenderer } from './Renderer';
import { ColumnsEditor } from './Editor';

export default defineBlock({
  type: 'columns',
  label: 'Колонки',
  icon: 'Columns2',
  isContainer: true,
  defaultProps: { gap: 24, ratio: 'equal', columns: 2 },
  schema: z.object({
    gap: z.number(),
    ratio: z.enum(['equal', '50/50', '30/70', '70/30']),
    columns: z.number().min(2).max(6),
  }),
  render: ColumnsRenderer,
  editor: ColumnsEditor,
});