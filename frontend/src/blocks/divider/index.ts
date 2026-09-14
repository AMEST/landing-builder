import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { DividerRenderer } from './Renderer';
import { DividerEditor } from './Editor';

export default defineBlock({
  type: 'divider',
  label: 'Разделитель',
  icon: 'Minus',
  isContainer: false,
  defaultProps: { style: 'solid', color: '#e5e7eb' },
  schema: z.object({
    style: z.enum(['solid', 'dashed', 'dotted']),
    color: z.string(),
  }),
  render: DividerRenderer,
  editor: DividerEditor,
});