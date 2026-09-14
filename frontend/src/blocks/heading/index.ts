import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { HeadingRenderer } from './Renderer';
import { HeadingEditor } from './Editor';

export default defineBlock({
  type: 'heading',
  label: 'Заголовок',
  icon: 'Heading',
  isContainer: false,
  defaultProps: { text: 'Заголовок', level: 2, align: 'left', color: '#000000' },
  schema: z.object({
    text: z.string().max(500),
    level: z.union([z.literal(1), z.literal(2), z.literal(3)]),
    align: z.enum(['left', 'center', 'right']),
    color: z.string(),
  }),
  render: HeadingRenderer,
  editor: HeadingEditor,
});