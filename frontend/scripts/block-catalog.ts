import { createHash } from 'node:crypto';
import { z } from 'zod';
import type { BlockContract } from '../src/shared/blocks/types';
import { toJsonSchema } from './block-schema';

const definitions = import.meta.glob<{ default: BlockContract }>('../src/blocks/*/definition.ts', { eager: true });
const registryEntries = Object.keys(import.meta.glob('../src/blocks/*/index.ts')).sort();

const common = {
  customClass: z.string().describe('Space-separated CSS class names on the block wrapper.').optional(),
  customStyle: z.string().describe('Inline CSS declarations on the block wrapper.').optional(),
};

const examples: Record<string, Record<string, unknown>> = {
  section: { padding: 'lg', background: '#f8fafc' },
  columns: { columns: 3, gap: 32 },
  heading: { text: 'Book a consultation', level: 1 },
  text: { html: '<p>Tell us about your project.</p>' },
  image: { src: '/api/media/000000000000000000000001', alt: 'Product photograph' },
  slider: { images: ['/api/media/000000000000000000000001', '/api/media/000000000000000000000002'] },
  table: { rows: [['Plan', 'Includes'], ['Basic', 'Consultation']] },
  button: { label: 'Get in touch', href: '#contact' },
  link: { label: 'Contact us', href: '/contact' },
  iframe: { src: 'https://example.com/embed', height: 360 },
  html: { raw: '<p>Additional information</p>' },
  navbar: { brandType: 'text', brandText: 'Example', sticky: true },
  divider: { style: 'dashed' },
  feedback: { formId: '000000000000000000000001', title: 'Send a request' },
};

type RecipeBlock = { type: string; props?: Record<string, unknown>; children?: RecipeBlock[] };

const recipes: { name: string; description: string; blocks: RecipeBlock[] }[] = [
  { name: 'hero', description: 'Introduce the offer and link to the contact form.', blocks: [
    { type: 'section', props: { padding: 'lg' }, children: [
      { type: 'heading', props: { level: 1, text: 'Book a consultation' } },
      { type: 'text', props: { html: '<p>Tell us about your project.</p>' } },
      { type: 'button', props: { label: 'Get in touch', href: '#contact' } },
    ] },
  ] },
  { name: 'benefits', description: 'Use one text block per benefit. Columns stack on phones.', blocks: [
    { type: 'heading', props: { text: 'Benefits' } },
    { type: 'columns', props: { columns: 3 }, children: [
      { type: 'text', props: { html: '<p>Personal consultation</p>' } },
      { type: 'text', props: { html: '<p>Clear pricing</p>' } },
      { type: 'text', props: { html: '<p>Ongoing support</p>' } },
    ] },
  ] },
  { name: 'contacts', description: 'Replace the sample email address with your contact details.', blocks: [
    { type: 'heading', props: { text: 'Contact' } },
    { type: 'link', props: { label: 'Email us', href: 'mailto:hello@example.com' } },
  ] },
  { name: 'feedback', description: 'Create a form and replace the sample formId with its ID.', blocks: [
    { type: 'section', props: { customClass: 'contact-section' }, children: [
      { type: 'feedback', props: examples.feedback },
    ] },
  ] },
];

function canonical(value: unknown): string {
  if (Array.isArray(value)) return '[' + value.map(canonical).join(',') + ']';
  if (value && typeof value === 'object') {
    const entries = Object.entries(value).sort(([a], [b]) => a < b ? -1 : a > b ? 1 : 0);
    return '{' + entries.map(([key, val]) => JSON.stringify(key) + ':' + canonical(val)).join(',') + '}';
  }
  return JSON.stringify(value);
}

export function buildCatalog() {
  const entries = Object.entries(definitions).sort(([a], [b]) => a < b ? -1 : a > b ? 1 : 0);
  if (entries.some(([path, entry]) => path.split('/').at(-2) !== entry.default.type)
      || JSON.stringify(entries.map(([path]) => path.replace('definition.ts', 'index.ts'))) !== JSON.stringify(registryEntries)) {
    throw new Error('Block contracts must match the registered block types');
  }

  const contracts = new Map(Object.values(definitions).map(({ default: block }) => [block.type, block]));
  function normalize({ type, props, children }: RecipeBlock) {
    const contract = contracts.get(type);
    if (!contract || (children?.length && !contract.isContainer)) throw new Error(`Invalid recipe block ${type}`);
    const schema = (contract.schema as z.AnyZodObject).extend(common).strict();
    const result = schema.parse({ ...contract.defaultProps, ...props });
    return { type, props: result, ...(children && { children: children.map(normalize) }) };
  }

  const blocks = entries.map(([, { default: block }]) => {
    try {
      toJsonSchema(block.schema);
      const schema = (block.schema as z.AnyZodObject).extend(common).strict();
      const defaultProps = schema.parse(block.defaultProps);
      const example = examples[block.type];
      if (!example) throw new Error('Missing example');
      return {
        type: block.type,
        label: block.label,
        description: block.description,
        isContainer: block.isContainer,
        children: block.isContainer ? 'any_registered_block' : 'none',
        responsive: block.responsive,
        references: block.references ?? {},
        defaultProps,
        schema: toJsonSchema(schema),
        examples: [normalize({ type: block.type, props: example })],
      };
    } catch (error) {
      throw new Error(`Block ${block.type}: ${String(error)}`, { cause: error });
    }
  });
  const payload = { schemaVersion: 1, blocks, recipes: recipes.map(r => ({ ...r, blocks: r.blocks.map(normalize) })) };
  return { ...payload, catalogVersion: createHash('sha256').update(canonical(payload)).digest('hex') };
}
