import type { Block } from '../shared/types';
import { getBlockDefinition } from '../shared/blocks/registry';
import { CustomStyled } from '../shared/ui/CustomStyled';
import { useT } from '../i18n';

function UnknownBlock({ type }: { type: string }) {
  const t = useT();
  return (
    <div className="border border-dashed border-red-400 p-4 text-sm text-red-500">
      {t('canvas.unknownBlock', { type })}
    </div>
  );
}

export function BlockRenderer({ block }: { block: Block }) {
  const def = getBlockDefinition(block.type);
  if (!def) return <UnknownBlock type={block.type} />;

  const Renderer = def.render;
  return (
    <CustomStyled props={block.props}>
      <Renderer props={block.props}>
        {block.children?.map((child) => <BlockRenderer key={child.id} block={child} />)}
      </Renderer>
    </CustomStyled>
  );
}