import { mkdir, writeFile } from 'node:fs/promises';
import { buildCatalog } from './block-catalog';

const catalog = buildCatalog();
const output = new URL('../artifacts/mcp/', import.meta.url);
await mkdir(output, { recursive: true });
await writeFile(new URL('block-catalog.json', output), JSON.stringify(catalog, null, 2) + '\n');
