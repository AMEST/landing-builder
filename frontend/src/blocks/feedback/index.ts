import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { FeedbackRenderer } from './Renderer';
import { FeedbackEditor } from './Editor';

export default defineBlock({
  type: 'feedback',
  label: 'Обратная связь',
  icon: 'MessagesSquare',
  isContainer: false,
  defaultProps: { formId: null, title: 'Оставьте заявку', layout: 'stack' },
  schema: z.object({
    formId: z.string().nullable(),
    title: z.string().max(200),
    layout: z.enum(['stack', 'two-columns']),
  }),
  render: FeedbackRenderer,
  editor: FeedbackEditor,
});