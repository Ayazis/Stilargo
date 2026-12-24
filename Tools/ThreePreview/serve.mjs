import { createServer } from 'node:http';
import { createReadStream, existsSync, readdirSync } from 'node:fs';
import { spawn } from 'node:child_process';

const types = {
    css:'text/css; charset=utf-8',js:'text/javascript; charset=utf-8',html:'text/html; charset=utf-8',
    jpg:'image/jpeg',png:'image/png',json:'application/json',ogg:'audio/ogg'
};

export function createPreviewServer(root) {
    const files = new Set(readdirSync(root));
    return createServer((request, response) => {
        const file = request.url.split('?')[0].slice(1) || 'index.html';
        if (!files.has(file)) return response.writeHead(404).end();
        response.setHeader('Content-Type', types[file.split('.').pop()] || 'application/octet-stream');
        createReadStream(new URL(file, root)).on('error', () => response.destroy()).pipe(response);
    });
}

if (import.meta.main) {
    const launcherSite = new URL('./site/',import.meta.url);
    const isLauncher = existsSync(new URL('index.html',launcherSite));
    const root = isLauncher ? launcherSite : new URL('../../Builds/Web/',import.meta.url);
    const port = Number(process.argv[2] ?? (isLauncher ? 0 : 48139));
    const server = createPreviewServer(root);
    server.listen(port,'127.0.0.1',() => {
        const url = 'http://127.0.0.1:'+server.address().port;
        console.log('Stilargo is running at '+url+'\nClose this window to stop the server.');
        if (isLauncher && process.argv[2]===undefined) spawn('explorer.exe',[url]);
    });
}
