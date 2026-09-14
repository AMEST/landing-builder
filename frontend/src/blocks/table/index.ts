import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { TableRenderer } from './Renderer';
import { TableEditor } from './Editor';

export default defineBlock({
  type: 'table',
  label: 'Таблица',
  icon: 'Table',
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
  render: TableRenderer,
  editor: TableEditor,
});