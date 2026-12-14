import { readdir, readFile, access } from 'node:fs/promises';
import { join, relative } from 'node:path';
import { fileURLToPath } from 'node:url';

const frontendRoot = join(fileURLToPath(new URL('..', import.meta.url)));
const appRoot = join(frontendRoot, 'src', 'app');

async function walk(directory) {
  const entries = await readdir(directory, { withFileTypes: true });
  const files = [];
  for (const entry of entries) {
    const path = join(directory, entry.name);
    if (entry.isDirectory()) files.push(...(await walk(path)));
    else files.push(path);
  }
  return files;
}

const componentFiles = (await walk(appRoot)).filter(
  (path) => path.endsWith('.component.ts') && !path.endsWith('.component.spec.ts'),
);
const failures = [];

for (const sourcePath of componentFiles) {
  const source = await readFile(sourcePath, 'utf8');
  const directory = sourcePath.slice(0, sourcePath.lastIndexOf('/'));
  const baseName = sourcePath.slice(sourcePath.lastIndexOf('/') + 1).replace(/\.ts$/, '');

  if (/\btemplate\s*:/.test(source)) {
    failures.push(`${relative(frontendRoot, sourcePath)} contains an inline template.`);
  }
  if (/\bstyles\s*:/.test(source)) {
    failures.push(`${relative(frontendRoot, sourcePath)} contains inline styles.`);
  }

  for (const suffix of ['.html', '.scss', '.spec.ts']) {
    const sibling = join(directory, `${baseName.replace(/\.component$/, '')}.component${suffix}`);
    try {
      await access(sibling);
    } catch {
      failures.push(`${relative(frontendRoot, sibling)} is missing.`);
    }
  }

  if (!/templateUrl\s*:/.test(source)) {
    failures.push(`${relative(frontendRoot, sourcePath)} must use templateUrl.`);
  }
  if (!/styleUrl\s*:/.test(source) && !/styleUrls\s*:/.test(source)) {
    failures.push(`${relative(frontendRoot, sourcePath)} must use an external stylesheet.`);
  }
}

if (failures.length) {
  for (const failure of failures) process.stderr.write(`FAIL ${failure}\n`);
  process.exitCode = 1;
} else {
  process.stdout.write(`PASS ${componentFiles.length} Angular components use external TS/HTML/SCSS/spec files.\n`);
}
