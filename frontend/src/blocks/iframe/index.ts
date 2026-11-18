import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { IframeRenderer } from './Renderer';
import { IframeEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: IframeRenderer,
  editor: IframeEditor,
});
