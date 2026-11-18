import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { SliderRenderer } from './Renderer';
import { SliderEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: SliderRenderer,
  editor: SliderEditor,
});
