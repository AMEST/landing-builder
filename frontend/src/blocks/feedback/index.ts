import { defineBlock } from '../../shared/blocks/types';
import definition from './definition';
import { FeedbackRenderer } from './Renderer';
import { FeedbackEditor } from './Editor';

export default defineBlock({
  ...definition,
  render: FeedbackRenderer,
  editor: FeedbackEditor,
});
