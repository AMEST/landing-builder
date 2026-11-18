import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'text',
  label: 'Текст',
  icon: 'Type',
  description: "Renders formatted rich text.",
  responsive: "Text wraps within the available width.",
  isContainer: false,
  defaultProps: {
    html: '<p>Текст</p>',
    align: 'left',
    color: '#000000',
    bodySize: 16,
    h2Size: 24,
    h3Size: 20,
  },
  schema: z.object({
    html: z.string().max(10000),
    align: z.enum(['left', 'center', 'right']),
    color: z.string(),
    bodySize: z.number().describe("Body font size in pixels."),
    h2Size: z.number().describe("Heading font size in pixels."),
    h3Size: z.number().describe("Heading font size in pixels."),
  }),
} satisfies BlockContract;
