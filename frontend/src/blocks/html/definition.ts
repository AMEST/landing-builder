import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'html',
  label: 'HTML-блок',
  icon: 'Code2',
  description: "Renders custom HTML according to the site security policy.",
  responsive: "Layout depends on the supplied HTML.",
  isContainer: false,
  defaultProps: { raw: '' },
  schema: z.object({ raw: z.string() }),
} satisfies BlockContract;
