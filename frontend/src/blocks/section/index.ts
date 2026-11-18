import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { SectionRenderer } from './Renderer';
import { SectionEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: SectionRenderer,
  editor: SectionEditor,
});
