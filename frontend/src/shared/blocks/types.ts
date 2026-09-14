import type { ComponentType, ReactNode } from 'react';
import type { z } from 'zod';
import type { Block } from '../types';

export interface BlockRenderProps {
  props: Record<string, unknown>;
  children?: ReactNode;
}

export interface BlockEditorProps {
  block: Block;
  onChange: (props: Record<string, unknown>) => void;
}

export interface BlockDefinition {
  type: string;
  label: string;
  icon: string;
  isContainer: boolean;
  defaultProps: Record<string, unknown>;
  schema: z.ZodTypeAny;
  render: ComponentType<BlockRenderProps>;
  editor?: ComponentType<BlockEditorProps>;
}

export function defineBlock(def: BlockDefinition): BlockDefinition {
  return def;
}

export type BlockDefinitionMap = Record<string, BlockDefinition>;