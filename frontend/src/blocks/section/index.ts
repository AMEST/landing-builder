import { defineBlock } from '../../shared/blocks/types';
import { z } from 'zod';
import { SectionRenderer } from './Renderer';
import { SectionEditor } from './Editor';

export default defineBlock({
  type: 'section',
  label: 'Секция',
  icon: 'RectangleHorizontal',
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
    width: z.string(),
    widthUnit: z.enum(['px', '%', 'vw']),
    height: z.string(),
    heightUnit: z.enum(['px', '%', 'vh']),
    maxWidth: z.string(),
  }),
  render: SectionRenderer,
  editor: SectionEditor,
});