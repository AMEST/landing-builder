import type { ComponentType, ReactNode } from 'react';
import type { z } from 'zod';
import type { Block } from '../types';

export interface BlockRenderProps {
  props: Record<string, unknown>;
  children?: ReactNode;
  /** true, когда блок отрисовывается в canvas редактора, а не на реальной странице. */
  editing?: boolean;
}

export interface BlockEditorProps {
  block: Block;
  onChange: (props: Record<string, unknown>) => void;
}

export interface BlockContract {
  type: string;
  label: string;
  icon: string;
  description: string;
  responsive: string;
  references?: Record<string, 'form' | 'media'>;
  isContainer: boolean;
  defaultProps: Record<string, unknown>;
  schema: z.ZodTypeAny;
}

export interface BlockDefinition extends BlockContract {
  render: ComponentType<BlockRenderProps>;
  editor?: ComponentType<BlockEditorProps>;
}

export function defineBlock(def: BlockDefinition): BlockDefinition {
  return def;
}

export type BlockDefinitionMap = Record<string, BlockDefinition>;