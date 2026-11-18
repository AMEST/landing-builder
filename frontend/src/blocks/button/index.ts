import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { ButtonRenderer } from './Renderer';
import { ButtonEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: ButtonRenderer,
  editor: ButtonEditor,
});
