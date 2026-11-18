import { describe, expect, it } from 'vitest';
import { z } from 'zod';
import { buildCatalog } from './block-catalog';
import { toJsonSchema } from './block-schema';

describe('MCP block catalog', () => {
  it('matches the registry and produces a stable version with valid defaults and examples', () => {
    const catalog = buildCatalog();
    expect(catalog.blocks.map(block => block.type)).toEqual([
      'button', 'columns', 'divider', 'feedback', 'heading', 'html', 'iframe',
      'image', 'link', 'navbar', 'section', 'slider', 'table', 'text',
    ]);
    expect(catalog.recipes.map(recipe => recipe.name)).toEqual(['hero', 'benefits', 'contacts', 'feedback']);
    expect(catalog.catalogVersion).toMatch(/^[a-f0-9]{64}$/);
    expect(buildCatalog()).toEqual(catalog);

    for (const block of catalog.blocks) {
      expect(block.schema.properties).toMatchObject({ customClass: { type: 'string' }, customStyle: { type: 'string' } });
      expect(block.examples).toHaveLength(1);
      expect(block.examples[0].type).toBe(block.type);
    }
  });

  it('rejects unsupported constraints, effects and coercions', () => {
    expect(() => toJsonSchema(z.string().email())).toThrow('Unsupported ZodString check email');
    expect(() => toJsonSchema(z.string().transform(value => value.length))).toThrow('Unsupported schema ZodEffects');
    expect(() => toJsonSchema(z.coerce.number())).toThrow('Unsupported coercion');
  });
});
