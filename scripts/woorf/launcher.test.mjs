import { mkdtempSync, readFileSync, writeFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { once } from 'node:events';
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

const entry = fileURLToPath(new URL('../../woorf.mjs', import.meta.url));

function invoke(...args) {
    return spawnSync(process.execPath, [entry, ...args], {
        cwd: import.meta.dirname, encoding: 'utf8', timeout: 60000
    });
}

function cli(args, expected = 0) {
    const result = invoke('--json', ...args);
    assert.equal(result.status, expected, result.stderr || result.stdout);
    const report = JSON.parse(result.stdout);
    assert.equal(report.exitCode, expected);
    return report;
}

test('redirected input prints help without prompting', () => {
    assert.match(invoke().stdout, /Usage/);
});

test('discovers games and named tests from outside the root', () => {
    const report = cli(['list']);
    assert.equal(report.projects.obby, 'examples/obby');
    assert.ok(report.suites.includes('character-controller'));
});

test('dry run preserves multiplayer and quoted capture paths', () => {
    const plan = cli(['play', 'obby', '--clients', '2', '--dry-run', '--', '--capture', '.local/my frame.bmp']);
    assert.deepEqual(plan.steps.at(-1).args.slice(1),
        ['examples/obby', '--play', '--clients', '2', '--capture', '.local/my frame.bmp']);
});

test('import creates a named project and protects existing output', t => {
    const root = mkdtempSync(join(tmpdir(), 'woorf-import-'));
    t.after(() => rmSync(root, { recursive: true, force: true }));
    const input = join(root, 'My Place.rbxlx');
    const output = join(root, 'New Project');
    writeFileSync(input, '<roblox version="4"><Item class="Workspace" referent="W"/></roblox>');
    cli(['import', input, output]);
    const manifest = JSON.parse(readFileSync(join(output, 'woorf.project.json'), 'utf8'));
    assert.equal(manifest.name, 'My Place');
    assert.match(cli(['import', input, output, '--no-build'], 2).error, /already exists/i);
});

test('import requires both paths', () => {
    assert.match(cli(['import', 'Game.rbxl', '--dry-run'], 2).error, /directory/i);
});

test('browser build, refresh and serve share one output directory', () => {
    const build = cli(['build', 'web', 'obby', '--dry-run']);
    const refresh = cli(['refresh', 'obby', '--dry-run']);
    const serve = cli(['serve', 'obby', '--port', '9010', '--dry-run']);
    assert.ok(build.steps[0].args.includes('artifacts/browser-obby'));
    assert.ok(refresh.steps[0].args.includes('artifacts/browser-obby/wwwroot/game.json'));
    assert.ok(serve.steps[0].args.includes('artifacts/browser-obby/wwwroot'));
    assert.ok(serve.steps[0].args.includes('9010'));
    assert.ok(serve.steps[0].args.includes('127.0.0.1'));
});

test('PowerShell forwards viewer options without requiring a delimiter', () => {
    const result = spawnSync('pwsh', ['-NoProfile', '-File', entry.replace('.mjs', '.ps1'),
        'play', 'obby', '--frames', '10', '--hidden', '--capture', '.local/a b.bmp', '--dry-run', '--json'],
        { encoding: 'utf8' });
    assert.equal(result.status, 0, result.stderr || result.stdout);
    assert.deepEqual(JSON.parse(result.stdout).steps.at(-1).args.slice(-5),
        ['--frames', '10', '--hidden', '--capture', '.local/a b.bmp']);
});

test('browser checks point at the game built by the launcher', () => {
    const report = cli(['test', 'brickbattle-browser', '--dry-run']);
    assert.deepEqual(report.steps[0].args,
        ['scripts/test-brickbattle-browser.mjs', 'artifacts/browser-brickbattle/wwwroot']);
});

test('unknown tests, invalid options and invalid ports fail before execution', () => {
    for (const args of [['test', 'typo'], ['play', 'no-such-game'], ['serve', '--port', '0'],
        ['test', '--unknown'], ['test', 'graphics', '--case', 'abc'], ['build', 'typo'],
        ['play', '--clients', '5'], ['render', '--hidden'], ['play', '--width', '9999']]) {
        assert.ok(cli([...args, '--dry-run'], 2).error);
    }
});

test('runs a real Luau file from another directory and captures output', () => {
    const report = cli(['run', 'examples/hello.luau']);
    assert.match(report.steps.at(-1).stdout, /hello world/);
});

test('local preview serves WASM and rejects access outside the published site', async t => {
    const { createPreview } = await import('./server.mjs');
    const root = mkdtempSync(join(tmpdir(), 'woorf-preview-'));
    t.after(() => rmSync(root, { recursive: true, force: true }));
    writeFileSync(join(root, 'index.html'), 'test page');
    writeFileSync(join(root, 'sample.wasm'), 'sample');
    const server = createPreview(root);
    server.listen(0, '127.0.0.1');
    await once(server, 'listening');
    t.after(() => server.close());
    const url = 'http://127.0.0.1:' + server.address().port;
    assert.equal(await (await fetch(url)).text(), 'test page');
    assert.equal((await fetch(url + '/sample.wasm')).headers.get('content-type'), 'application/wasm');
    assert.equal((await fetch(url + '/..%2foutside')).status, 403);
    assert.equal((await fetch(url + '/missing')).status, 404);
});

test('case filtering executes real tests and rejects empty matches', () => {
    const result = cli(['test', '--case', 'prints hello world']);
    assert.match(result.steps.at(-1).stdout, /PASS prints hello world/);
    assert.match(cli(['test', '--case', 'woorf-impossible-match', '--no-build'], 1).error, /no.*match/i);
});
