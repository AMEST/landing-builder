import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'heading',
  label: 'Заголовок',
  icon: 'Heading',
  description: "Renders a semantic heading from level 1 to 3.",
  responsive: "Text wraps within the available width.",
  isContainer: false,
  defaultProps: { text: 'Заголовок', level: 2, align: 'left', color: '#000000' },
  schema: z.object({
    text: z.string().max(500),
    level: z.union([z.literal(1), z.literal(2), z.literal(3)]),
    align: z.enum(['left', 'center', 'right']),
    color: z.string(),
  }),
} satisfies BlockContract;
