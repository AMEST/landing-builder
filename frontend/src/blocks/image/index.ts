import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { ImageRenderer } from './Renderer';
import { ImageEditor } from './Editor';

export default defineBlock({
  type: 'image',
  label: 'Картинка',
  icon: 'Image',
  isContainer: false,
  defaultProps: { src: '', alt: '', width: 100, radius: 0, align: 'left' },
  schema: z.object({
    src: z.string(),
    alt: z.string(),
    width: z.number().or(z.string()).optional(),
    radius: z.number().or(z.string()).optional(),
    align: z.enum(['left', 'center', 'right']),
  }),
  render: ImageRenderer,
  editor: ImageEditor,
});