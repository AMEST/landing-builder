import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { ColumnsRenderer } from './Renderer';
import { ColumnsEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: ColumnsRenderer,
  editor: ColumnsEditor,
});
