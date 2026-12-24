import {copyFileSync,mkdirSync,readdirSync,readFileSync,writeFileSync} from 'node:fs';

const web = '../../Builds/Web/';
const output = '../../Builds/Offline/';
mkdirSync(output+'assets',{recursive:true});

// Browsers forbid module imports and fetch from file://. Use an inline module
// map and lazy classic scripts for the binary data in the double-click build.
function installReader() {
    const transfers = new Map();
    const parts = new WeakMap();
    globalThis.receiveChunk = base64 => {
        const bytes = Uint8Array.fromBase64 ? Uint8Array.fromBase64(base64)
            : Uint8Array.from(atob(base64),c=>c.charCodeAt(0));
        parts.get(document.currentScript).push(bytes);
    };
    globalThis.localAsset = async file => {
        if (!transfers.has(file)) {
            const transfer = new Promise((resolve,reject)=>{
                const script = document.createElement('script');
                const chunks = [];
                parts.set(script,chunks);
                script.onload = () => {
                    script.remove();
                    if (!chunks.length) reject(Error('Empty asset '+file));
                    else resolve(new Blob(chunks));
                };
                script.onerror = () => {
                    script.remove();
                    reject(Error('Missing assets/'+file+'.js. Keep Play.html with the assets folder.'));
                };
                script.src = 'assets/'+encodeURIComponent(file)+'.js';
                document.head.append(script);
            });
            transfers.set(file,transfer);
            const forget = ()=>transfers.delete(file);
            transfer.then(forget,forget);
        }
        return new Response(await transfers.get(file));
    };
}

const imports = {};
function moduleEntry(file) {
    const code = readFileSync(web+file,'utf8').replace(/(['"])\.\/([\w.]+\.js)\1/g,'$1local/$2$1');
    const specifier = file==='three.module.js' ? 'three' : 'local/'+file;
    imports[specifier] = 'data:text/javascript;base64,'+Buffer.from(code).toString('base64');
}

function writeAsset(file) {
    const bytes = readFileSync(web+file);
    const step = 3*1024*1024;
    for (let offset=0;offset<bytes.length;offset+=step) {
        const encoded = bytes.toString('base64',offset,offset+step);
        writeFileSync(output+'assets/'+file+'.js','receiveChunk("'+encoded+'");\n',{flag:offset?'a':'w'});
    }
}

for (const file of readdirSync(web)) {
    if (file.endsWith('.js')) moduleEntry(file);
    else if (/\.(png|jpg|json|bin|hdr|ogg)$/.test(file)) writeAsset(file);
    else if (/\.(md|txt)$/.test(file)) copyFileSync(web+file,output+file);
}

const html = readFileSync(web+'index.html','utf8')
    .replace('<link rel="stylesheet" href="game.css">','<style>'+readFileSync(web+'game.css','utf8')+'</style>')
    .replace(/<script type="importmap">.*?<\/script>/,()=>
        '<script>('+installReader.toString()+')()</script>\n<script type="importmap">'+JSON.stringify({imports})+'</script>')
    .replace('<script type="module" src="town.js"></script>',"<script type=\"module\">import 'local/town.js';</script>");
writeFileSync(output+'Play.html',html);
console.log('Web build ready in Builds/Web. For local play, open Builds/Offline/Play.html.');
