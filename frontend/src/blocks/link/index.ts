import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { LinkRenderer } from './Renderer';
import { LinkEditor } from './Editor';

export default defineBlock({
  type: 'link',
  label: 'Ссылка',
  icon: 'Link2',
  isContainer: false,
  defaultProps: { label: 'Подробнее', href: '#', target: '_self', color: '#2563eb', underline: 'underline', align: 'left' },
  schema: z.object({
    label: z.string().max(200),
    href: z.string(),
    target: z.enum(['_self', '_blank']),
    color: z.string(),
    underline: z.enum(['underline', 'none']),
    align: z.enum(['left', 'center', 'right']),
  }),
  render: LinkRenderer,
  editor: LinkEditor,
});