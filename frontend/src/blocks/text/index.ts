import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { TextRenderer } from './Renderer';
import { TextEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: TextRenderer,
  editor: TextEditor,
});
