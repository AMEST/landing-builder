import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { DividerRenderer } from './Renderer';
import { DividerEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: DividerRenderer,
  editor: DividerEditor,
});
