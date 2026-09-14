import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { HtmlRenderer } from './Renderer';
import { HtmlEditor } from './Editor';

export default defineBlock({
  type: 'html',
  label: 'HTML-блок',
  icon: 'Code2',
  isContainer: false,
  defaultProps: { raw: '' },
  schema: z.object({ raw: z.string() }),
  render: HtmlRenderer,
  editor: HtmlEditor,
});