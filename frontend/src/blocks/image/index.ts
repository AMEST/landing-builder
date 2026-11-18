import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { ImageRenderer } from './Renderer';
import { ImageEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: ImageRenderer,
  editor: ImageEditor,
});
