export async function loadAsset(file) {
    const response = globalThis.localAsset ? await globalThis.localAsset(file) : await fetch(file);
    if (!response.ok) throw Error('Could not load '+file);
    return response;
}

export async function loadSky(loader) {
    if (!globalThis.localAsset) return loader.loadAsync('sky.hdr');
    const blob = await (await loadAsset('sky.hdr')).blob();
    const url = URL.createObjectURL(blob);
    try {
        return await loader.loadAsync(url);
    } finally {
        URL.revokeObjectURL(url);
    }
}
