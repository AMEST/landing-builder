import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { LinkRenderer } from './Renderer';
import { LinkEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: LinkRenderer,
  editor: LinkEditor,
});
