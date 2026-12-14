const CACHE_NAME = 'site-cache-v1';
const OFFLINE_URL = '/offline.html';

// فایل‌هایی که باید از قبل کش شوند
const PRECACHE_ASSETS = [
    '/',
    '/offline.html',
    '/manifest.json',
    '/favicon.PNG', 
];

// نصب: کش کردن فایل‌های اولیه
self.addEventListener('install', (event) => {
    event.waitUntil(
        caches.open(CACHE_NAME).then((cache) => {
            return cache.addAll(PRECACHE_ASSETS);
        }).then(() => self.skipWaiting())
    );
});

// فعال‌سازی: پاک کردن کش‌های قدیمی
self.addEventListener('activate', (event) => {
    event.waitUntil(
        caches.keys().then((cacheNames) => {
            return Promise.all(
                cacheNames
                    .filter((name) => name !== CACHE_NAME)
                    .map((name) => caches.delete(name))
            );
        }).then(() => self.clients.claim())
    );
});

// دریافت: استراتژی Network First برای صفحات، Cache First برای فایل‌های استاتیک
self.addEventListener('fetch', (event) => {
    const request = event.request;

    // فقط درخواست‌های GET را مدیریت کن
    if (request.method !== 'GET') return;

    // درخواست‌های غیر هم‌منبع (مثل API های خارجی) را نادیده بگیر
    const url = new URL(request.url);
    if (url.origin !== self.location.origin) return;

    // برای ناوبری (صفحات HTML): Network First با fallback به کش و سپس صفحه آفلاین
    if (request.mode === 'navigate') {
        event.respondWith(
            fetch(request)
                .then((response) => {
                    const copy = response.clone();
                    caches.open(CACHE_NAME).then((cache) => cache.put(request, copy));
                    return response;
                })
                .catch(() => {
                    return caches.match(request).then((cached) => {
                        return cached || caches.match(OFFLINE_URL);
                    });
                })
        );
        return;
    }

    // برای فایل‌های استاتیک: Cache First با به‌روزرسانی در پس‌زمینه
    event.respondWith(
        caches.match(request).then((cached) => {
            const fetchPromise = fetch(request).then((response) => {
                if (response && response.status === 200) {
                    const copy = response.clone();
                    caches.open(CACHE_NAME).then((cache) => cache.put(request, copy));
                }
                return response;
            }).catch(() => cached);

            return cached || fetchPromise;
        })
    );
});