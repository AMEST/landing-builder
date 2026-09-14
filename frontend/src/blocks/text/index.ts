import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { TextRenderer } from './Renderer';
import { TextEditor } from './Editor';

export default defineBlock({
  type: 'text',
  label: 'Текст',
  icon: 'Type',
  isContainer: false,
  defaultProps: { html: '<p>Текст</p>', align: 'left', color: '#000000' },
  schema: z.object({
    html: z.string().max(10000),
    align: z.enum(['left', 'center', 'right']),
    color: z.string(),
  }),
  render: TextRenderer,
  editor: TextEditor,
});