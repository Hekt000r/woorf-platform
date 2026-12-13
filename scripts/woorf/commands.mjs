import { existsSync, readdirSync, statSync } from 'node:fs';
import { basename, resolve } from 'node:path';
import { parseArgs } from 'node:util';

export const help = `Woorf  /  developer launcher

Usage   ./woorf [command] [options]        or node woorf.mjs ...
        No arguments in a terminal opens the interactive menu.

  list                             Projects and test suites
  import <place> <new-directory>   Convert a .rbxl or .rbxlx place
  build                            Native Luau bridge and .NET binaries
  build web [game]                 Publish a browser game
  play [game] [--clients N]        Desktop play
  render [game]                    Open the scene viewer
  run <game|file.luau>             Headless runtime
  test [suite]                     Main suite or one named suite
  test --case "text"               Filter Luau integration cases
  web [game]                       Publish and serve on localhost
  refresh [game]                   Re-export game files without rebuilding WASM
  serve [game] [--port N]          Serve an existing browser build (default 8000)

Options
  --json          One JSON result for finite commands
  --dry-run       Show the exact commands without executing
  --release       Use Release for desktop builds, tests and runs
  --no-build      Reuse existing desktop binaries for tests and runs
  --port N        Local port for web and serve
  --frames N      Stop after N frames (required with --hidden or --capture)
  --capture PATH  Save the last frame to a BMP file
  --width/--height N, --hidden, --profile PATH    Viewer options
  -- ...          Forward additional arguments (quote '--' in PowerShell)

Projects default to brickbattle when present, otherwise obby.
Paths are relative to the repository. Run ./woorf list for names.`;

const standalone = `camera context-actions shared-globals bindable-function brickcolor
roblox-import tools network-lifecycle physics-broad-phase core-gui arena arena-engine
character-animation presentation gui-editing obby-hud gui-layout browser-callbacks
gui-startup gui-text gui-input-payload gui-sizing browser-export gui-graphics
multiplayer-visible multiplayer-play multiplayer-input sky sky-graphics touch-replication
multiplayer-graphics obby character-controller character-lifecycle character-view
character-input character-replication character-graphics character-network graphics-math
graphics-scene physics-isolation graphics physics-clock physics-foundation`.split(/\s+/);
const brick = ['brickbattle-tools', 'brickbattle-bridge', 'brickbattle-cascade',
    'brickbattle-volley', 'brickbattle-collapse'];
const browserTests = {
    'brickbattle-browser': ['test-brickbattle-browser', 'brickbattle'],
    'obby-browser': ['test-browser-runtime', 'obby'],
    'arena-browser': ['test-arena-runtime', 'last-platform']
};
export const suites = ['all', 'brickbattle', ...brick, ...standalone, ...Object.keys(browserTests), 'launcher'];
export const projects = Object.create(null);
for (const entry of readdirSync('examples', { withFileTypes: true })) {
    if (entry.isDirectory() && existsSync('examples/' + entry.name + '/woorf.project.json'))
        projects[entry.name] = 'examples/' + entry.name;
}
if (existsSync('brickbattle-play/woorf.project.json')) projects.brickbattle = 'brickbattle-play';
export const defaultGame = projects.brickbattle ? 'brickbattle' : 'obby';

const flag = { type: 'boolean' };
const value = { type: 'string' };
const desktop = { release: flag, 'no-build': flag };
const viewer = { ...desktop, frames: value, hidden: flag, capture: value, width: value, height: value, profile: value };
const options = {
    list: {}, help: {}, build: { release: flag }, play: { ...viewer, clients: value },
    render: viewer, run: desktop, import: desktop, test: { ...desktop, case: value },
    web: { port: value }, serve: { port: value }, refresh: {}
};

function requireValid(condition, message) {
    if (!condition) throw new Error(message);
}

function number(input, max, name) {
    requireValid(/^[1-9]\d*$/.test(input) && Number(input) <= max, 'Invalid ' + name);
    return input;
}

function projectPath(name, allowScript = false) {
    const path = projects[name] ?? name;
    requireValid(path && !path.startsWith('-') && (existsSync(path + '/woorf.project.json') ||
        (allowScript && /\.luau?$/.test(path) && existsSync(path) && statSync(path).isFile())),
        'Unknown project or script: ' + name + '. Try ./woorf list');
    return path;
}

function nativeBuild(config) {
    const steps = [];
    if (!existsSync('build/native/CMakeCache.txt'))
        steps.push(['cmake', '-S', 'native', '-B', 'build/native', '-G', 'Ninja', '-DCMAKE_BUILD_TYPE=Release']);
    steps.push(['cmake', '--build', 'build/native', '--target', 'woorf_luau', '--parallel', '4']);
    const tests = 'tests/Woorf.Cli.Tests';
    if (!existsSync(tests + '/obj/project.assets.json'))
        steps.push(['dotnet', 'restore', tests, '--configfile', 'NuGet.Config']);
    steps.push(['dotnet', 'build', tests, '--no-restore', '-c', config, '-v:q']);
    return steps;
}

function testCommands(suite, filter, dll) {
    requireValid(suites.includes(suite), 'Unknown test suite: ' + suite + '. Try ./woorf list');
    if (filter !== undefined) {
        requireValid(suite === 'all' && filter.trim(), 'Use --case with a nonempty filter and no suite');
        return [['dotnet', dll, '--case', filter]];
    }
    if (Object.hasOwn(browserTests, suite)) {
        const [script, game] = browserTests[suite];
        return [['node', 'scripts/' + script + '.mjs', browserOutput(game) + '/wwwroot']];
    }
    if (suite === 'all') return [['dotnet', dll]];
    if (suite === 'launcher') return [['node', '--test', 'scripts/woorf/launcher.test.mjs']];
    if (suite === 'brickbattle' || brick.includes(suite)) {
        const tests = suite === 'brickbattle' ? brick.slice(0, 2) : [suite];
        return tests.map(test => ['dotnet', dll, '--' + test, projectPath('brickbattle')]);
    }
    return [['dotnet', dll, '--' + suite]];
}

function browserOutput(name) {
    const slug = basename(resolve(projectPath(name)));
    return 'artifacts/browser-' + (slug === 'brickbattle-play' ? 'brickbattle' : slug);
}

function browserCommands(command, name, flags) {
    const path = projectPath(name);
    const output = browserOutput(name);
    const root = output + '/wwwroot';
    const script = ['pwsh', '-NoProfile', '-File'];
    const publish = [...script, 'scripts/build-browser.ps1', '-Project', path, '-Output', output];
    if (command === 'build') return [publish];
    if (command !== 'web' && !flags['dry-run'])
        requireValid(existsSync(root + '/index.html'), 'Missing browser build. Run ./woorf build web ' + name);
    if (command === 'refresh')
        return [[...script, 'scripts/export-browser-game.ps1', '-Project', path, '-Output', root + '/game.json']];
    const port = number(flags.port ?? '8000', 65535, 'port');
    requireValid(!flags.json || flags['dry-run'], 'Live servers require streaming output. Omit --json.');
    const server = ['serve', root, port, '127.0.0.1'];
    return command === 'web' ? [publish, server] : [server];
}

function viewerArgs(flags) {
    const args = [];
    for (const [key, max] of Object.entries({ clients: 4, frames: 2147483647, width: 8192, height: 8192 })) {
        if (flags[key] !== undefined) args.push('--' + key, number(flags[key], max, key));
    }
    requireValid(flags.frames || (!flags.hidden && flags.capture === undefined), '--hidden and --capture require --frames N');
    if (flags.hidden) args.push('--hidden');
    for (const key of ['capture', 'profile']) {
        if (flags[key] !== undefined) args.push('--' + key, flags[key]);
    }
    return args;
}

function commands(command, positional, flags, extra) {
    const [target, game] = positional;
    const config = flags.release ? 'Release' : 'Debug';
    requireValid(!extra.length || ['run', 'render', 'play'].includes(command), 'Unexpected forwarded arguments');
    if (command === 'build') {
        requireValid(target === undefined || target === 'web', 'Expected build or build web [game]');
        if (!target) return nativeBuild(config);
        return browserCommands(command, game ?? defaultGame, flags);
    }
    if (['web', 'serve', 'refresh'].includes(command))
        return browserCommands(command, target ?? defaultGame, flags);
    const steps = flags['no-build'] ? [] : nativeBuild(config);
    if (command === 'test') {
        const dll = 'tests/Woorf.Cli.Tests/bin/' + config + '/net9.0/Woorf.Cli.Tests.dll';
        const tests = testCommands(target ?? 'all', flags.case, dll);
        return tests[0][0] === 'node' ? tests : [...steps, ...tests];
    }
    const cli = ['dotnet', 'src/Woorf.Cli/bin/' + config + '/net9.0/Woorf.Cli.dll'];
    if (command === 'import') {
        const [input, output] = positional;
        requireValid(input && output, 'Usage: ./woorf import <place.rbxl|place.rbxlx> <new-directory>');
        requireValid(existsSync(input) && statSync(input).isFile(), 'Place file not found: ' + input);
        requireValid(!existsSync(output), 'Import output already exists: ' + output);
        return [...steps, [...cli, 'import-roblox', input, output]];
    }
    requireValid(command !== 'run' || target, 'Specify a project or script for run');
    const path = projectPath(target ?? defaultGame, command !== 'play');
    const mode = command === 'run' ? [] : ['--' + command];
    mode.push(...viewerArgs(flags));
    return [...steps, [...cli, path, ...mode, ...extra]];
}

export function plan(argv) {
    const separator = argv.indexOf('--');
    const args = separator < 0 ? argv : argv.slice(0, separator);
    const extra = separator < 0 ? [] : argv.slice(separator + 1);
    const command = args.find(arg => !arg.startsWith('-')) ?? 'help';
    requireValid(Object.hasOwn(options, command), 'Unknown command: ' + command);
    const { values, positionals } = parseArgs({ args, allowPositionals: true,
        options: { json: flag, 'dry-run': flag, help: { ...flag, short: 'h' }, ...options[command] } });
    positionals.shift();
    if (values.help || command === 'help') return { help };
    requireValid(positionals.length <= (['build', 'import'].includes(command) ? 2 : command === 'list' ? 0 : 1),
        'Too many arguments for ' + command);
    if (command === 'list') return { projects, suites, defaultGame };
    const steps = commands(command, positionals, values, extra).map(([file, ...args]) => ({ file, args }));
    return { command, dryRun: !!values['dry-run'], steps };
}
