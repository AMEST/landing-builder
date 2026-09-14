import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { ButtonRenderer } from './Renderer';
import { ButtonEditor } from './Editor';

export default defineBlock({
  type: 'button',
  label: 'Кнопка',
  icon: 'MousePointerClick',
  isContainer: false,
  defaultProps: { label: 'Нажмите', href: '#', variant: 'primary', size: 'md' },
  schema: z.object({
    label: z.string().max(200),
    href: z.string(),
    variant: z.enum(['primary', 'secondary', 'outline']),
    size: z.enum(['sm', 'md', 'lg']),
  }),
  render: ButtonRenderer,
  editor: ButtonEditor,
});