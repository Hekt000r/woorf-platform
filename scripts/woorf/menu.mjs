import { createInterface, emitKeypressEvents } from 'node:readline';
import { resolve } from 'node:path';
import { stdin, stdout } from 'node:process';
import { defaultGame, projects, suites } from './commands.mjs';

const color = (n, text) => process.env.NO_COLOR ? text : '\x1b[' + n + 'm' + text + '\x1b[0m';
const actions = [
    ['Play on desktop', 'play'],
    ['Play with two clients', 'play', '--clients', '2'],
    ['Build and serve in browser', 'web'],
    ['Serve existing browser build', 'serve'],
    ['Refresh browser game files', 'refresh'],
    ['Build browser release', 'build', 'web'],
    ['Build desktop and tests', 'build'],
    ['Run tests', 'test'],
    ['Run headless', 'run'],
    ['View scene', 'render'],
    ['Import .rbxl/.rbxlx', 'import'],
    ['Change project', 'project'],
    ['Quit', 'quit']
];

function draw(title, game, labels, index) {
    const limit = Math.max(1, (stdout.rows || 24) - 9);
    const first = Math.max(0, Math.min(index - Math.floor(limit / 2), labels.length - limit));
    const rows = labels.slice(first, first + limit).map((label, i) =>
        i + first === index ? color('1;36', '  › ' + label) : '    ' + label);
    stdout.write(['\x1b[2J\x1b[H', '  ' + color('1;36', 'WOORF') + '    ' + game,
        '', '  ' + title + '    ' + color(90, (index + 1) + '/' + labels.length), '',
        ...rows, '', color(90, '  ↑ ↓  Move    Enter  Select    Esc  Back    Q  Quit'), ''].join('\n'));
}

async function choose(title, game, labels, index = 0) {
    const redraw = () => draw(title, game, labels, index);
    stdin.setRawMode(true);
    stdin.resume();
    stdout.write('\x1b[?25l');
    stdout.on('resize', redraw);
    try {
        redraw();
        return await new Promise(resolve => {
            function onKey(text, key) {
                const name = key?.name;
                if (name === 'up' || name === 'k') index--;
                else if (name === 'down' || name === 'j') index++;
                else if (name === 'home') index = 0;
                else if (name === 'end') index = labels.length - 1;
                else if (['return', 'enter', 'escape', 'q'].includes(name) || (key?.ctrl && name === 'c')) {
                    stdin.off('keypress', onKey);
                    resolve(name === 'escape' ? -1 : name === 'q' || key.ctrl ? -2 : index);
                    return;
                } else return;
                index = (index + labels.length) % labels.length;
                redraw();
            }
            stdin.on('keypress', onKey);
        });
    } finally {
        stdout.off('resize', redraw);
        stdin.setRawMode(false);
        stdin.pause();
        stdout.write('\x1b[?25h');
    }
}

async function promptImport() {
    stdout.write('\x1b[2J\x1b[H  Import .rbxl/.rbxlx    Leave either path blank to cancel.\n\n');
    const lines = createInterface({ input: stdin, output: stdout });
    lines.on('SIGINT', () => lines.close());
    const args = ['import'];
    stdout.write('Place file: ');
    try {
        for await (const line of lines) {
            const path = line.trim().replace(/^(["'])(.*)\1$/, '$2');
            if (!path) return -1;
            args.push(path);
            if (args.length === 3) return args;
            stdout.write('New project directory: ');
        }
        return -1;
    } finally {
        lines.close();
    }
}

async function selectCommand(action, game) {
    const [label, name, ...options] = action;
    if (name === 'import') return promptImport();
    if (name === 'test') {
        const choices = ['all', 'brickbattle', 'character-controller', 'graphics', 'launcher',
            ...suites.filter(s => !['all', 'brickbattle', 'character-controller', 'graphics', 'launcher'].includes(s)).sort()];
        const index = await choose(label, game, choices);
        return index < 0 ? index : ['test', choices[index]];
    }
    if (name === 'build') return options.length ? ['build', 'web', game] : ['build'];
    return [name, game, ...options];
}

export async function menu(run) {
    emitKeypressEvents(stdin);
    let game = defaultGame;
    const names = Object.keys(projects);
    let selected = 0;
    while (true) {
        const index = await choose('Actions', game, actions.map(a => a[0]), selected);
        if (index < 0 || actions[index][1] === 'quit') return;
        selected = index;
        if (actions[index][1] === 'project') {
            const choice = await choose('Project', game, names, names.indexOf(game));
            if (choice === -2) return;
            if (choice >= 0) { game = names[choice]; selected = 0; }
            continue;
        }
        const args = await selectCommand(actions[index], game);
        if (args === -2) return;
        if (args === -1) continue;
        const command = args.map(arg => /\s/.test(arg) ? '"' + arg + '"' : arg).join(' ');
        stdout.write('\x1b[2J\x1b[H' + color(36, './woorf ' + command) + '\n\n');
        const code = await run(args);
        if (!code && args[0] === 'import') {
            game = resolve(args[2]);
            if (!names.includes(game)) names.push(game);
            selected = 0;
        }
        console.log(color(code ? 31 : 32, code ? 'Exited with code ' + code : 'Done') + '    Enter  Menu    Q  Quit');
        stdin.setRawMode(true);
        stdin.resume();
        const key = await new Promise(resolve => stdin.once('keypress', (_, key) => resolve(key)));
        stdin.setRawMode(false);
        stdin.pause();
        if (key.name === 'q' || key.ctrl && key.name === 'c') return;
    }
}
