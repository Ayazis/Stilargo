// Takes the Three.js reference shots of the look contest: the match as it opens inside the start house, with and
// without interface, and the "Explore town" views at blue hour.
// Usage: node capture_web.mjs <Play.html> <output folder> <Chrome profile folder> [light indices, default 2 = blue hour]
import {spawn} from 'node:child_process';
import {writeFileSync} from 'node:fs';
import {pathToFileURL} from 'node:url';
import {setTimeout as delay} from 'node:timers/promises';

const [page, output, profile, lights = '2'] = process.argv.slice(2);
if (!profile) throw Error('Usage: node capture_web.mjs <Play.html> <output folder> <profile folder> [lights]');
const views = {bridge: 0, quayside: 1, overview: 2, ruin: 3, waterline: 4};
const lightNames = ['golden', 'overcast', 'bluehour', 'sunset'];
const size = {width: 1600, height: 900};

const chrome = spawn('C:/Program Files/Google/Chrome/Application/chrome.exe', [
    '--headless=new', '--no-first-run', '--disable-background-networking', '--use-angle=d3d11',
    `--window-size=${size.width},${size.height}`, '--user-data-dir=' + profile, '--remote-debugging-port=0', 'about:blank'
], {windowsHide: true, stdio: ['ignore', 'ignore', 'pipe']});
try {
    const endpoint = await new Promise(resolve => chrome.stderr.on('data', data => {
        const match = /DevTools listening on ws:\/\/127.0.0.1:(\d+)/.exec(String(data));
        if (match) resolve('http://127.0.0.1:' + match[1]);
    }));
    const pages = await (await fetch(endpoint + '/json/list')).json();
    const socket = new WebSocket(pages.find(p => p.type === 'page').webSocketDebuggerUrl);
    await new Promise(resolve => socket.onopen = resolve);
    const pending = new Map();
    let id = 0;
    socket.onmessage = event => {
        const message = JSON.parse(event.data);
        if (message.id) pending.get(message.id)(message.result ?? message.error);
    };
    const send = (method, params = {}) => new Promise(resolve => {
        pending.set(++id, resolve);
        socket.send(JSON.stringify({id, method, params}));
    });
    const run = async expression =>
        (await send('Runtime.evaluate', {expression, returnByValue: true, awaitPromise: true})).result?.value;
    await send('Emulation.setDeviceMetricsOverride', {...size, deviceScaleFactor: 1, mobile: false});
    await send('Page.navigate', {url: pathToFileURL(page).href});
    for (let i = 0; i < 90 && await run("document.querySelector('output')?.hidden") !== true; i++) await delay(500);
    console.log(await run(`(() => { const gl = document.querySelector('canvas').getContext('webgl2');
        return gl.getParameter(gl.getExtension('WEBGL_debug_renderer_info').UNMASKED_RENDERER_WEBGL); })()`));
    const shoot = async name => {
        const {data} = await send('Page.captureScreenshot', {format: 'png'});
        writeFileSync(`${output}/${name}.png`, Buffer.from(data, 'base64'));
        console.log('saved', name);
    };
    await delay(2500);
    await shoot('house_start_hud');
    await run(`document.head.insertAdjacentHTML('beforeend',
        '<style id="bare">body>*:not(canvas){visibility:hidden!important}</style>')`);
    await delay(300);
    await shoot('house_start');
    await run(`document.querySelector('#bare').remove();`);
    await run("document.querySelector('#pause').click(); document.querySelector('#tour').click();");
    await delay(500);
    for (const light of lights.split(',').map(Number)) {
        await run(`document.querySelectorAll('#light button')[${light}].click()`);
        for (const [name, view] of Object.entries(views)) {
            await run(`document.querySelectorAll('#view button')[${view}].click(); document.querySelector('#hide').click();`);
            await delay(1500);
            await shoot(`${lightNames[light]}_${name}`);
        }
    }
    await send('Browser.close');
    socket.close();
} finally {
    await delay(400);
    chrome.kill();
}
