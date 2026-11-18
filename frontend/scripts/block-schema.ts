import type { z } from 'zod';

type Schema = Record<string, unknown>;

export function toJsonSchema(schema: z.ZodTypeAny): Schema {
  const definition = schema._def;
  const describe = (result: Schema) => definition.description
    ? { ...result, description: definition.description }
    : result;

  switch (definition.typeName) {
    case 'ZodString':
    case 'ZodNumber': {
      if (definition.coerce) throw new Error(`Unsupported coercion in ${definition.typeName}`);
      const isString = definition.typeName === 'ZodString';
      const result: Schema = { type: isString ? 'string' : 'number' };
      for (const check of definition.checks) {
        if (isString && check.kind === 'min') setBound('minLength', check.value, Math.max);
        else if (isString && check.kind === 'max') setBound('maxLength', check.value, Math.min);
        else if (!isString && check.kind === 'min') setBound(check.inclusive ? 'minimum' : 'exclusiveMinimum', check.value, Math.max);
        else if (!isString && check.kind === 'max') setBound(check.inclusive ? 'maximum' : 'exclusiveMaximum', check.value, Math.min);
        else if (!isString && check.kind === 'int') result.type = 'integer';
        else if (!isString && check.kind === 'finite') continue;
        else throw new Error(`Unsupported ${definition.typeName} check ${check.kind}`);
      }
      return describe(result);

      function setBound(key: string, value: number, choose: (a: number, b: number) => number) {
        result[key] = typeof result[key] === 'number' ? choose(result[key], value) : value;
      }
    }
    case 'ZodBoolean':
      return describe({ type: 'boolean' });
    case 'ZodEnum':
      return describe({ type: 'string', enum: definition.values });
    case 'ZodLiteral':
      if (definition.value !== null && !['string', 'boolean', 'number'].includes(typeof definition.value)
          || (typeof definition.value === 'number' && !Number.isFinite(definition.value)))
        throw new Error('Unsupported Zod literal');
      return describe({ const: definition.value });
    case 'ZodOptional':
      return describe(toJsonSchema(definition.innerType));
    case 'ZodNullable':
      return describe({ anyOf: [toJsonSchema(definition.innerType), { type: 'null' }] });
    case 'ZodUnion':
      return describe({ anyOf: definition.options.map(toJsonSchema) });
    case 'ZodArray': {
      const exact = definition.exactLength?.value;
      const min = Math.max(definition.minLength?.value ?? 0, exact ?? 0);
      const max = Math.min(definition.maxLength?.value ?? Infinity, exact ?? Infinity);
      return describe({
        type: 'array',
        items: toJsonSchema(definition.type),
        ...(min > 0 && { minItems: min }),
        ...(Number.isFinite(max) && { maxItems: max }),
      });
    }
    case 'ZodObject': {
      if (definition.catchall._def.typeName !== 'ZodNever' || definition.unknownKeys === 'passthrough')
        throw new Error('Unsupported ZodObject additional properties');
      const shape = Object.entries<z.ZodTypeAny>(definition.shape());
      return describe({
        type: 'object',
        properties: Object.fromEntries(shape.map(([name, prop]) => [name, toJsonSchema(prop)])),
        required: shape.filter(([, prop]) => prop._def.typeName !== 'ZodOptional').map(([name]) => name),
        additionalProperties: false,
      });
    }
    default:
      throw new Error(`Unsupported schema ${definition.typeName}`);
  }
}
