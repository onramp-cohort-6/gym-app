/*
 * Service worker for web push (Phase 7). Served from the site root as /firebase-messaging-sw.js.
 *
 * It deliberately does NOT load the Firebase SDK: the page creates the push subscription (the SDK does
 * that on the page, with its config baked into the build), and this worker only has to show what FCM
 * delivers and open the app when it is clicked. So the worker needs no Firebase configuration (nothing
 * to pass in through a query string) and pulls no script from a third-party host.
 *
 * FCM's HTTP v1 payload for web arrives as { notification: { title, body }, data, fcmMessageId }.
 * A payload without a notification is shown with a generic title rather than dropped.
 *
 * Foreground: while a page of the app is visible, the worker posts our own message to the visible pages
 * instead of showing a system notification. Firebase's page-side onMessage cannot be used: it only hears
 * messages posted by the Firebase SDK's own worker. Keep FOREGROUND_PUSH_TYPE in step with
 * src/infrastructure/push/webPush.ts.
 */

const FOREGROUND_PUSH_TYPE = 'app.push.foreground'

self.addEventListener('install', () => self.skipWaiting())
self.addEventListener('activate', (event) => event.waitUntil(self.clients.claim()))

self.addEventListener('push', (event) => {
    let payload = {}
    try {
        payload = event.data ? event.data.json() : {}
    } catch (error) {
        payload = {}
    }

    const notification = payload.notification || {}
    const title = notification.title || 'New notification'

    // A visible page shows the message itself (as an in-app toast), so hand it over and do not show it twice.
    event.waitUntil(
        self.clients
            .matchAll({ type: 'window', includeUncontrolled: true })
            .then((clients) => {
                const visible = clients.filter((client) => client.visibilityState === 'visible')
                if (visible.length > 0) {
                    const message = {
                        type: FOREGROUND_PUSH_TYPE,
                        title: notification.title || '',
                        body: notification.body || '',
                    }
                    visible.forEach((client) => client.postMessage(message))
                    return undefined
                }
                return self.registration.showNotification(title, {
                    body: notification.body || '',
                    icon: '/favicon.svg',
                    data: payload.data || {},
                })
            }),
    )
})

self.addEventListener('notificationclick', (event) => {
    event.notification.close()
    event.waitUntil(
        self.clients
            .matchAll({ type: 'window', includeUncontrolled: true })
            .then((clients) => {
                const open = clients.find((client) => 'focus' in client)
                return open ? open.focus() : self.clients.openWindow('/')
            }),
    )
})
