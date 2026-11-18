import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { HtmlRenderer } from './Renderer';
import { HtmlEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: HtmlRenderer,
  editor: HtmlEditor,
});
