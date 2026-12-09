// Service Worker
const CACHE_VERSION = "cilios-v17"; // <- suba esse número toda vez que quiser forçar atualização
const APP_SHELL = [
    "/css/tema.css",
    "/css/beauty-theme.css",
    "/css/site.css",
    "/manifest.json",
    "/offline.html",
    "/icons/icon-192.png",
    "/icons/icon-512.png",
    "/icons/favicon-32.png",
    "/icons/favicon-64.png",
    "/img/veloora-simbolo.png",
    "/img/veloora-simbolo-branco.png",
    "/js/offline-sync.js",
    "/lib/bootstrap/css/bootstrap.min.css",
    "/lib/bootstrap/js/bootstrap.bundle.min.js",
    "/fonts/bricolage-grotesque-latin-wght-normal.woff2",
    "/fonts/figtree-latin-wght-normal.woff2",
    "/fonts/alex-brush-latin-400-normal.woff2"
];

self.addEventListener("install", (event) => {
    event.waitUntil(
        caches.open(CACHE_VERSION).then((cache) => cache.addAll(APP_SHELL))
    );
    self.skipWaiting();
});

self.addEventListener("activate", (event) => {
    event.waitUntil(
        caches.keys().then((keys) =>
            Promise.all(keys.filter((k) => k !== CACHE_VERSION).map((k) => caches.delete(k)))
        )
    );
    self.clients.claim();
});

self.addEventListener("fetch", (event) => {
    const req = event.request;
    if (req.method !== "GET") return;

    // Rede primeiro (pega sempre a versão mais nova). Só usa cache se estiver offline.
    event.respondWith(
        fetch(req)
            .then((res) => {
                const clone = res.clone();
                caches.open(CACHE_VERSION).then((cache) => cache.put(req, clone));
                return res;
            })
            .catch(() =>
                caches.match(req, { ignoreSearch: true }).then((cached) => {
                    if (cached) return cached;
                    if (req.mode === "navigate") return caches.match("/offline.html");
                })
            )
    );
});