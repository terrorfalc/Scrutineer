// Scrutineer service worker: pages come from the network first; each page viewed is kept on the phone,
// so with no signal the last copy shows (marked as a saved copy). Account pages are never kept,
// and signing out clears everything kept.
const CACHE = 'scrutineer-v1';
const NETWORK_TIMEOUT_MS = 6000;

self.addEventListener('install', () => self.skipWaiting());

self.addEventListener('activate', event => event.waitUntil((async () => {
    for (const key of await caches.keys())
        if (key !== CACHE) await caches.delete(key);
    await self.clients.claim();
})()));

self.addEventListener('fetch', event => {
    const request = event.request;
    const url = new URL(request.url);
    if (url.origin !== self.location.origin) return;

    if (url.pathname.toLowerCase().startsWith('/account/logout')) {
        event.waitUntil(caches.delete(CACHE));
        return;
    }

    if (request.method !== 'GET' || url.pathname.toLowerCase().startsWith('/account')) return;

    if (isAsset(url)) {
        event.respondWith(cacheFirst(request));
    } else if (request.mode === 'navigate' || (request.headers.get('Accept') || '').includes('text/html')) {
        event.respondWith(networkFirstPage(request));
    }
});

function isAsset(url) {
    return url.pathname.startsWith('/_framework/') || url.pathname.startsWith('/lib/')
        || /\.(css|js|png|svg|ico|webmanifest|woff2?)$/.test(url.pathname);
}

async function cacheFirst(request) {
    const cache = await caches.open(CACHE);
    const saved = await cache.match(request);
    if (saved) return saved;
    const response = await fetch(request);
    if (response.ok) cache.put(request, response.clone());
    return response;
}

async function networkFirstPage(request) {
    const cache = await caches.open(CACHE);
    const key = request.url;
    try {
        const response = await withTimeout(fetch(request), NETWORK_TIMEOUT_MS);
        if (response.ok && !response.redirected && response.type === 'basic') {
            await cache.put(key, response.clone());
            // The home-screen icon opens "/", which redirects to a car; keep the last checklist viewed for it.
            if (/^\/cars\/\d+\/?$/.test(new URL(key).pathname))
                await cache.put(new URL('/', self.location.origin).href, response.clone());
        }
        return response;
    } catch {
        const saved = await cache.match(key);
        if (!saved) return offlinePage();
        const html = (await saved.text()).replace('data-from="network"', 'data-from="cache"');
        return new Response(html, { headers: { 'Content-Type': 'text/html; charset=utf-8' } });
    }
}

function withTimeout(promise, ms) {
    return new Promise((resolve, reject) => {
        const timer = setTimeout(() => reject(new Error('timeout')), ms);
        promise.then(value => { clearTimeout(timer); resolve(value); }, error => { clearTimeout(timer); reject(error); });
    });
}

function offlinePage() {
    return new Response(
        '<!DOCTYPE html><meta name="viewport" content="width=device-width, initial-scale=1">' +
        '<title>Offline</title><body style="font-family:system-ui;padding:2rem;max-width:30rem;margin:auto">' +
        '<h1>No signal</h1><p>This page hasn\'t been opened on this phone before, so there\'s no saved copy. ' +
        'Pages you have opened (like your checklist) still work.</p><p><a href="/">Back to my car</a></p>',
        { headers: { 'Content-Type': 'text/html; charset=utf-8' } });
}
