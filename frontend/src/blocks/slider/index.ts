import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { SliderRenderer } from './Renderer';
import { SliderEditor } from './Editor';

export default defineBlock({
  type: 'slider',
  label: 'Слайдер',
  icon: 'Images',
  isContainer: false,
  defaultProps: {
    images: [],
    autoplay: true,
    interval: 5000,
  },
  schema: z.object({
    images: z.array(z.string()),
    autoplay: z.boolean(),
    interval: z.number(),
  }),
  render: SliderRenderer,
  editor: SliderEditor,
});