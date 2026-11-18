import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'slider',
  label: 'Слайдер',
  icon: 'Images',
  description: "Displays an image carousel.",
  responsive: "The carousel fills its container width.",
  references: {"images/*": "media"},
  isContainer: false,
  defaultProps: {
    images: [],
    autoplay: true,
    interval: 5000,
  },
  schema: z.object({
    images: z.array(z.string()),
    autoplay: z.boolean(),
    interval: z.number().describe("Autoplay interval in milliseconds."),
  }),
} satisfies BlockContract;
