// Copies the game art from art-source/image into Unity's Resources/Sprites
// (git-ignored), as in Breakitthru: art-source stays the single source of truth.
// Run after every clone and after editing art (build.ps1 runs it for you):
//   node unity/Tools/sync-assets.mjs
// Files named *-source.* are the full-size originals and aren't copied.
import { cpSync, mkdirSync, readdirSync, rmSync, statSync } from 'node:fs';
import { dirname, join, relative } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const from = join(root, 'art-source', 'image');
const to = join(root, 'unity', 'Assets', 'PewPewSquad', 'Resources', 'Sprites');

function* pngs(dir) {
  for (const name of readdirSync(dir)) {
    const p = join(dir, name);
    if (statSync(p).isDirectory()) yield* pngs(p);
    else if (name.endsWith('.png') && !name.includes('-source.')) yield p;
  }
}

// Start clean so renamed or deleted art does not linger (Unity recreates the .meta files)
rmSync(to, { recursive: true, force: true });
let n = 0;
for (const file of pngs(from)) {
  const dest = join(to, relative(from, file));
  mkdirSync(dirname(dest), { recursive: true });
  cpSync(file, dest);
  n++;
}
console.log(`${n} images -> ${relative(root, to)}`);
