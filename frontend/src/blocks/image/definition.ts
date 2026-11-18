import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'image',
  label: 'Картинка',
  icon: 'Image',
  description: "Displays a media image or an external image URL.",
  responsive: "The image scales down to the available width.",
  references: {"src": "media"},
  isContainer: false,
  defaultProps: { src: '', alt: '', width: 100, radius: 0, align: 'left' },
  schema: z.object({
    src: z.string(),
    alt: z.string(),
    width: z.number().or(z.string()).optional().describe("Pixel number or CSS width string."),
    radius: z.number().or(z.string()).optional().describe("Corner radius in pixels."),
    align: z.enum(['left', 'center', 'right']),
  }),
} satisfies BlockContract;
