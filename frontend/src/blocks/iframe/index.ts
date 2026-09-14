import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { IframeRenderer } from './Renderer';
import { IframeEditor } from './Editor';

export default defineBlock({
  type: 'iframe',
  label: 'Iframe',
  icon: 'Frame',
  isContainer: false,
  defaultProps: { src: '', height: 400, allowFullscreen: true },
  schema: z.object({
    src: z.string(),
    height: z.number(),
    allowFullscreen: z.boolean(),
  }),
  render: IframeRenderer,
  editor: IframeEditor,
});