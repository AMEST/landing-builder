import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'iframe',
  label: 'Iframe',
  icon: 'Frame',
  description: "Embeds a URL in a frame.",
  responsive: "The frame fills its container width.",
  isContainer: false,
  defaultProps: { src: '', height: 400, allowFullscreen: true },
  schema: z.object({
    src: z.string(),
    height: z.number().describe("Frame height in pixels."),
    allowFullscreen: z.boolean(),
  }),
} satisfies BlockContract;
