import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { NavbarRenderer } from './Renderer';
import { NavbarEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: NavbarRenderer,
  editor: NavbarEditor,
});
