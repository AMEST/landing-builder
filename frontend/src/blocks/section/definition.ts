import type { BlockContract } from '../../shared/blocks/types';
import { z } from 'zod';

export default {
  type: 'section',
  label: 'Секция',
  icon: 'RectangleHorizontal',
  description: "Groups content in a section with a background, spacing and width controls.",
  responsive: "Content stays within the viewport at the default width.",
  references: {"backgroundImage": "media"},
  isContainer: true,
  defaultProps: {
    padding: 'md',
    horizontalPadding: 'sm',
    contentAlign: 'stretch',
    background: '#ffffff',
    backgroundImage: '',
    backgroundSize: 'cover',
    width: '100',
    widthUnit: '%',
    height: '',
    heightUnit: 'px',
    maxWidth: '1200',
  },
  schema: z.object({
    padding: z.enum(['none', 'sm', 'md', 'lg']),
    horizontalPadding: z.enum(['none', 'sm', 'md', 'lg']),
    contentAlign: z.enum(['stretch', 'center']),
    background: z.string(),
    backgroundImage: z.string(),
    backgroundSize: z.enum(['cover', 'contain']),
    width: z.string().describe("Width in widthUnit."),
    widthUnit: z.enum(['px', '%', 'vw']),
    height: z.string().describe("Minimum height in heightUnit, or empty."),
    heightUnit: z.enum(['px', '%', 'vh']),
    maxWidth: z.string().describe("Maximum inner width in pixels."),
  }),
} satisfies BlockContract;
