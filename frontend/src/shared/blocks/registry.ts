import type { BlockDefinition, BlockDefinitionMap } from './types';

const modules = import.meta.glob<{ default: BlockDefinition }>('../../blocks/*/index.ts', {
  eager: true,
});

export const registry: BlockDefinitionMap = Object.values(modules).reduce(
  (acc, mod) => {
    acc[mod.default.type] = mod.default;
    return acc;
  },
  {} as BlockDefinitionMap,
);

export function getBlockDefinition(type: string): BlockDefinition | undefined {
  return registry[type];
}