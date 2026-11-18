import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { HeadingRenderer } from './Renderer';
import { HeadingEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: HeadingRenderer,
  editor: HeadingEditor,
});
