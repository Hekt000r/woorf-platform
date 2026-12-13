import { createServer } from 'node:http';
import { mkdir, readFile } from 'node:fs/promises';
import { extname, resolve, sep } from 'node:path';
import { runPlayer } from './browser-player-test.mjs';

const root = resolve(process.argv[2] ?? 'artifacts/browser-brickbattle/wwwroot');
const directory = resolve('.local/browser-cascade');
await mkdir(directory, { recursive: true });
const game = JSON.parse(await readFile(resolve(root, 'game.json'), 'utf8'));
game.files['src/ServerScriptService/Equip.server.luau'] = `
task.wait(1)
local player = game.Players:GetPlayers()[1]
player.Backpack.RocketLauncher.Parent = player.Character
`;
const instancesPath = 'src/instances.json';
const instances = JSON.parse(game.files[instancesPath]);
const launcher = instances.find(i => i.name === 'StarterPack').children.find(i => i.name === 'RocketLauncher');
launcher.children.find(i => i.name === 'Server').source += `
task.wait(2)
local player = game.Players:GetPlayers()[1]
if Tool.Parent ~= player.Character then return end
local tower = workspace.Doomspires[player.Team.Name == "BLUE" and "GREEN" or "BLUE"]
local bricks, targets = {}, {}
local lo, hi, minZ, maxZ = math.huge, -math.huge, math.huge, -math.huge
for _, p in ipairs(tower:GetDescendants()) do
    if p:IsA("BasePart") and not p.Anchored and string.sub(p.Name, 1, 9) == "WallBrick" then
        bricks[p] = p.Position
        lo = math.min(lo, p.Position.X)
        hi = math.max(hi, p.Position.X)
        minZ = math.min(minZ, p.Position.Z)
        maxZ = math.max(maxZ, p.Position.Z)
    end
end
for p, pos in pairs(bricks) do
    if pos.Y < 16 and pos.X < (lo + hi) / 2 then table.insert(targets, pos) end
end
table.sort(targets, function(a,b) return a.Y < b.Y or a.Y == b.Y and a.Z < b.Z end)
local head, root = player.Character.Head, player.Character.PrimaryPart
root.Anchored = true
root.Position += targets[math.floor(#targets / 2) + 1] - Vector3.new(45,0,0) - head.Position
task.wait(.25)
local impacts = 0
workspace.DescendantAdded:Connect(function(p) if p.Name == "ExplosionFlash" then impacts += 1 end end)
local start = head.Position
print("Cascade running")
for _, pos in ipairs(targets) do
    local outward = Vector3.new(pos.X - (lo+hi)/2, 0, pos.Z - (minZ+maxZ)/2).Unit
    head.Position = pos + outward * 18
    FireWep(player, pos)
end
head.Position = start
task.wait(5)
local upper = 0
for p, pos in pairs(bricks) do
    if pos.Y > 28 and (p.Position - pos).Magnitude > 1 then upper += 1 end
end
print("Cascade complete " .. impacts .. " " .. upper)
`;
game.files[instancesPath] = JSON.stringify(instances);
const page = (await readFile(resolve(root, 'index.html'), 'utf8')).replace('</body>', `<pre id="result" hidden>RUNNING</pre>
<script>
const result = document.querySelector('#result'), samples = [], intervals = [];
const raf = requestAnimationFrame.bind(window);
let previous;
let label;
const log = console.log.bind(console);
console.log = (...args) => {
    for (const arg of args) if (typeof arg === 'string' && arg.startsWith('Cascade ')) label = arg;
    log(...args);
};
window.requestAnimationFrame = callback => raf(time => {
    const begin = performance.now();
    callback(time);
    if (label === 'Cascade running' || (previous && label?.startsWith('Cascade complete'))) {
        samples.push(performance.now() - begin);
        if (previous) intervals.push(begin - previous);
        previous = begin;
    }
    if (label?.startsWith('Cascade complete') && result.textContent === 'RUNNING') {
        if (location.search.includes('trace')) console.log('Frame intervals ' + intervals.map(Math.round).join(','));
        const p95 = values => values.sort((a,b) => a-b)[Math.ceil(values.length*.95)-1];
        const [, , shots, upper] = label.split(' ');
        const ms = p95(intervals), passed = shots == 24 && upper > 0 && ms < 30;
        result.textContent = JSON.stringify({passed, results:[{passed, name:
            label + '; ' + samples.length + ' frames, p95 interval ' + ms.toFixed(1) +
            ' ms, p95 callback ' + p95(samples).toFixed(1) + ' ms'}]});
    }
    const status = document.querySelector('#status').textContent;
    if (/failed|Unable to start/i.test(status)) result.textContent = JSON.stringify({error:status});
});
</script></body>`);
const server = createServer(async (req, res) => {
    const path = resolve(root, '.' + new URL(req.url, 'http://localhost').pathname);
    try {
        const mime = { '.js':'text/javascript', '.wasm':'application/wasm', '.json':'application/json' };
        if (path === root) res.writeHead(200, {'Content-Type':'text/html'}).end(page);
        else if (path === resolve(root, 'game.json')) res.end(JSON.stringify(game));
        else if (path.startsWith(root + sep)) res.writeHead(200, {'Content-Type':mime[extname(path)] ?? 'application/octet-stream'}).end(await readFile(path));
        else res.writeHead(404).end();
    } catch { res.destroy(); }
});
await new Promise(done => server.listen(0, '127.0.0.1', done));
try {
    await runPlayer(process.env.CHROME_PATH ?? 'C:/Program Files/Google/Chrome/Application/chrome.exe',
        'http://127.0.0.1:' + server.address().port + (process.argv.includes('--trace') ? '/?trace' : '/'), directory);
} finally { server.closeAllConnections(); server.close(); }
