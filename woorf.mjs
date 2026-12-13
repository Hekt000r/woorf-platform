#!/usr/bin/env node
import { fileURLToPath } from 'node:url';
import { spawnSync } from 'node:child_process';
import { performance } from 'node:perf_hooks';

process.chdir(fileURLToPath(new URL('.', import.meta.url)));
const { plan } = await import('./scripts/woorf/commands.mjs');

function showCatalog({ projects, suites, defaultGame }) {
    console.log('Projects');
    for (const [name, path] of Object.entries(projects))
        console.log('  ' + name.padEnd(24) + path + (name === defaultGame ? '  (default)' : ''));
    console.log('\nTest suites\n  ' + suites.join('  '));
}

function execute(step, json) {
    const start = performance.now();
    const result = spawnSync(step.file, step.args, {
        stdio: json ? ['ignore', 'pipe', 'pipe'] : 'inherit',
        encoding: 'utf8', maxBuffer: 64 * 1024 * 1024
    });
    step.durationMs = Math.round(performance.now() - start);
    step.exitCode = result.status ?? (result.signal === 'SIGINT' ? 130 : 1);
    if (json) Object.assign(step, { stdout: result.stdout, stderr: result.stderr });
    if (result.error) {
        step.error = result.error.code === 'ENOENT'
            ? 'Cannot find ' + step.file + ' on PATH. See docs/launcher.md.'
            : result.error.message;
    } else if (json && step.exitCode && step.args.includes('--case') && result.stderr) {
        step.error = result.stderr.trim();
    }
}

async function run(args) {
    let report;
    const json = args.slice(0, args.includes('--') ? args.indexOf('--') : args.length).includes('--json');
    try {
        report = { ...plan(args), exitCode: 0 };
        if (!json && report.help) console.log(report.help);
        if (!json && report.projects) showCatalog(report);
        for (const step of report.steps ?? []) {
            if (!json) console.error('› ' + [step.file, ...step.args].map(s => /\s/.test(s) ? JSON.stringify(s) : s).join(' '));
            if (report.dryRun) continue;
            if (step.file === 'serve') {
                const { serve } = await import('./scripts/woorf/server.mjs');
                await serve(...step.args);
            } else execute(step, json);
            if (step.exitCode) {
                report.exitCode = step.exitCode;
                report.error = step.error ?? step.file + ' exited with code ' + step.exitCode;
                break;
            }
        }
    } catch (error) {
        report = { error: error.message, exitCode: 2 };
    }
    if (json) console.log(JSON.stringify(report));
    else if (report.error) console.error('Woorf: ' + report.error);
    return report.exitCode;
}

const args = process.argv.slice(2);
if (!args.length && process.stdin.isTTY && process.stdout.isTTY) {
    const { menu } = await import('./scripts/woorf/menu.mjs');
    await menu(run);
} else process.exitCode = await run(args);
