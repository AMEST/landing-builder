import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { TableRenderer } from './Renderer';
import { TableEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: TableRenderer,
  editor: TableEditor,
});
