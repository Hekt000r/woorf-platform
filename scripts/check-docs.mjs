import { existsSync, readFileSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { dirname, posix, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = resolve(dirname(fileURLToPath(import.meta.url)), '..');
const inventory = execFileSync('git', ['ls-files', '-z', '--cached', '--others', '--exclude-standard'], {
    cwd: root, encoding: 'utf8'
});
const files = new Set(inventory.split('\0').filter(path => path && existsSync(resolve(root, path))));
const source = [...files].filter(path =>
    !path.startsWith('vendor/') &&
    (/\.(cs|csproj|props|targets|slnx?|cpp|h|hpp|c|luau?|m?js|html|ps1)$/i.test(path) ||
        path.endsWith('CMakeLists.txt') || path === 'NuGet.Config'));
const guides = new Set([...files].filter(path => path.startsWith('docs/code/') && path.endsWith('.md')));
const index = 'docs/README.md';
const covered = new Set();
const indexed = new Set();
const errors = [];

for (const path of files) {
    if (!path.endsWith('.md') || path.startsWith('vendor/')) continue;
    const lines = readFileSync(resolve(root, path), 'utf8').split(/\r?\n/);
    let fenced = false;
    for (const [number, line] of lines.entries()) {
        if (/^\s*(```|~~~)/.test(line)) fenced = !fenced;
        if (fenced) continue;
        for (const match of line.matchAll(/\]\(([^)\s]+)\)/g)) {
            const [href] = match[1].split('#');
            if (!href || /^(?:[a-z]+:|\/\/)/i.test(href)) continue;
            const target = posix.join(posix.dirname(path), decodeURIComponent(href));
            if (!files.has(target) && ![...files].some(file => file.startsWith(target.replace(/\/$/, '') + '/'))) {
                errors.push(path + ':' + (number + 1) + ' broken link to ' + href);
            }
            if (guides.has(path)) covered.add(target);
            if (path === index) indexed.add(target);
        }
    }
}

for (const path of source) {
    if (!covered.has(path)) errors.push('Describe and link this file in docs/code/  ' + path);
}
for (const path of guides) {
    if (!indexed.has(path)) errors.push('Link this guide from docs/README.md  ' + path);
}
if (!files.has(index)) errors.push('Missing ' + index);
if (errors.length) {
    console.error(errors.join('\n'));
    process.exitCode = 1;
} else {
    console.log('Checked local Markdown paths and mapped ' + source.length + ' source and build files across ' + guides.size + ' guides.');
}
