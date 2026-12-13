import { createServer } from 'node:http';
import { createReadStream, realpathSync } from 'node:fs';
import { realpath, stat } from 'node:fs/promises';
import { extname, isAbsolute, relative, resolve, sep } from 'node:path';
import { once } from 'node:events';

const types = {
    '.html': 'text/html; charset=utf-8', '.js': 'text/javascript', '.json': 'application/json',
    '.wasm': 'application/wasm', '.css': 'text/css', '.png': 'image/png', '.svg': 'image/svg+xml'
};

function outside(root, path) {
    const name = relative(root, path);
    return isAbsolute(name) || name === '..' || name.startsWith('..' + sep);
}

export function createPreview(directory) {
    const root = realpathSync(directory);
    return createServer(async (request, response) => {
        if (!['GET', 'HEAD'].includes(request.method)) return response.writeHead(405).end();
        try {
            const name = decodeURIComponent(request.url.split('?')[0].slice(1)) || 'index.html';
            const path = resolve(root, name);
            if (outside(root, path)) return response.writeHead(403).end();
            const file = await realpath(path);
            if (outside(root, file)) return response.writeHead(403).end();
            const info = await stat(file);
            if (!info.isFile()) return response.writeHead(404).end();
            response.writeHead(200, { 'Content-Type': types[extname(file)] ?? 'application/octet-stream',
                'Content-Length': info.size, 'Cache-Control': 'no-store' });
            if (request.method === 'HEAD') return response.end();
            const stream = createReadStream(file);
            response.on('close', () => stream.destroy());
            stream.on('error', () => response.destroy()).pipe(response);
        } catch {
            response.writeHead(404).end();
        }
    });
}

export async function serve(directory, port, host) {
    const server = createPreview(directory);
    server.listen(Number(port), host);
    await once(server, 'listening');
    const input = process.stdin;
    const stop = () => {
        server.close();
        server.closeAllConnections();
    };
    const onInput = data => { if (/[qQ\x03]/.test(data.toString())) stop(); };
    process.once('SIGINT', stop);
    if (input.isTTY) {
        input.setRawMode(true);
        input.on('data', onInput);
        input.resume();
    }
    console.log('Open http://' + host + ':' + port + '/   •   Ctrl+C to stop' + (input.isTTY ? ' or press Q' : ''));
    try {
        await once(server, 'close');
    } finally {
        process.off('SIGINT', stop);
        if (input.isTTY) {
            input.off('data', onInput);
            input.setRawMode(false);
            input.pause();
        }
    }
}
