import FirebaseConfig, {
    FIREBASE_VAPID_KEY,
    isFirebaseConfigured,
} from '@/configs/firebase.config'

/**
 * Browser-side web push (Phase 7): permission, FCM token, foreground messages.
 *
 * Nothing in this file imports the Firebase SDK statically. `firebase/app` and `firebase/messaging` are
 * loaded with dynamic `import()` inside the functions below, so the SDK is a separate chunk that no page
 * downloads until a user clicks "Enable on this browser" (the foreground listener needs no Firebase code:
 * the worker posts those messages to the page itself). Callers must check the `pushDevices` flag and the
 * `notificationPush` capability first: this module does not know about either.
 */

/** Worker script served from the site root (`public/firebase-messaging-sw.js`). It needs no config. */
const SERVICE_WORKER_URL = '/firebase-messaging-sw.js'
/** Firebase's own default scope, so the worker never controls the app's pages. */
const SERVICE_WORKER_SCOPE = '/firebase-cloud-messaging-push-scope'
const MARKER_KEY = 'push.registeredDevice'
/** Message type the worker posts to a visible page. Keep in step with `public/firebase-messaging-sw.js`. */
const FOREGROUND_PUSH_TYPE = 'app.push.foreground'

export type WebPushSupport = 'supported' | 'unsupported' | 'not-configured'

export type WebPushTokenResult =
    | { status: 'ok'; token: string }
    | {
          status:
              | 'denied'
              | 'dismissed'
              | 'unsupported'
              | 'not-configured'
              | 'error'
      }

export interface ForegroundPush {
    title: string
    body: string
}

/** Which registry device is this browser (kept per user, so another account on the same browser never matches). */
export interface RegisteredMarker {
    userId: string
    deviceId: string
}

/** Synchronous capability check. Loads nothing. */
export function getWebPushSupport(): WebPushSupport {
    if (
        typeof window === 'undefined' ||
        !window.isSecureContext ||
        !('serviceWorker' in navigator) ||
        !('PushManager' in window) ||
        !('Notification' in window)
    ) {
        return 'unsupported'
    }
    return isFirebaseConfigured() ? 'supported' : 'not-configured'
}

/** The browser's current notification permission, or null when notifications do not exist here. */
export function getNotificationPermission(): NotificationPermission | null {
    return typeof window !== 'undefined' && 'Notification' in window
        ? Notification.permission
        : null
}

/** A short device name for the registry, from the user agent ("Chrome on Windows"). */
export function describeBrowser(): string {
    const ua = navigator.userAgent
    const browser = /Edg\//.test(ua)
        ? 'Edge'
        : /OPR\//.test(ua)
          ? 'Opera'
          : /Firefox\//.test(ua)
            ? 'Firefox'
            : /Chrome\//.test(ua)
              ? 'Chrome'
              : /Safari\//.test(ua)
                ? 'Safari'
                : 'Browser'
    const os = /Windows/.test(ua)
        ? 'Windows'
        : /Android/.test(ua)
          ? 'Android'
          : /iPhone|iPad/.test(ua)
            ? 'iOS'
            : /Mac OS X/.test(ua)
              ? 'macOS'
              : /Linux/.test(ua)
                ? 'Linux'
                : null
    return os ? `${browser} on ${os}` : browser
}

export function readRegisteredMarker(): RegisteredMarker | null {
    try {
        const raw = window.localStorage.getItem(MARKER_KEY)
        if (!raw) return null
        const parsed = JSON.parse(raw) as Partial<RegisteredMarker>
        return typeof parsed.userId === 'string' &&
            typeof parsed.deviceId === 'string'
            ? { userId: parsed.userId, deviceId: parsed.deviceId }
            : null
    } catch {
        return null
    }
}

export function writeRegisteredMarker(marker: RegisteredMarker) {
    try {
        window.localStorage.setItem(MARKER_KEY, JSON.stringify(marker))
    } catch {
        // Storage can be blocked; the device is still registered, it just is not recognised as this browser.
    }
}

export function clearRegisteredMarker() {
    try {
        window.localStorage.removeItem(MARKER_KEY)
    } catch {
        // Nothing to clear.
    }
}

async function loadMessaging() {
    const [app, messagingModule] = await Promise.all([
        import('firebase/app'),
        import('firebase/messaging'),
    ])
    const firebaseApp = app.getApps().length
        ? app.getApp()
        : app.initializeApp(FirebaseConfig)
    return {
        module: messagingModule,
        messaging: messagingModule.getMessaging(firebaseApp),
    }
}

/**
 * Asks for notification permission (the browser prompt, so call it only from a click handler), registers
 * the service worker and returns the FCM registration token. Never throws.
 */
export async function requestWebPushToken(): Promise<WebPushTokenResult> {
    const support = getWebPushSupport()
    if (support !== 'supported') return { status: support }

    try {
        const permission = await Notification.requestPermission()
        if (permission !== 'granted') {
            return {
                status: permission === 'denied' ? 'denied' : 'dismissed',
            }
        }

        const { module, messaging } = await loadMessaging()
        if (!(await module.isSupported())) return { status: 'unsupported' }

        const registration = await navigator.serviceWorker.register(
            SERVICE_WORKER_URL,
            { scope: SERVICE_WORKER_SCOPE },
        )

        const token = await module.getToken(messaging, {
            vapidKey: FIREBASE_VAPID_KEY,
            serviceWorkerRegistration: registration,
        })
        return token ? { status: 'ok', token } : { status: 'error' }
    } catch {
        return { status: 'error' }
    }
}

/**
 * Drops this browser's FCM token and its service worker. Run it after the device was deleted on the server
 * (the server entry is the source of truth; this only stops the browser from holding a dead token).
 * Never throws.
 */
export async function releaseWebPushToken(): Promise<void> {
    try {
        if (getWebPushSupport() === 'supported') {
            const { module, messaging } = await loadMessaging()
            await module.deleteToken(messaging)
        }
    } catch {
        // The token may already be gone.
    }
    try {
        const registration =
            await navigator.serviceWorker.getRegistration(SERVICE_WORKER_SCOPE)
        await registration?.unregister()
    } catch {
        // No worker to remove.
    }
}

const isForegroundPushMessage = (
    data: unknown,
): data is {
    type: typeof FOREGROUND_PUSH_TYPE
    title: unknown
    body: unknown
} =>
    typeof data === 'object' &&
    data !== null &&
    (data as { type?: unknown }).type === FOREGROUND_PUSH_TYPE

/**
 * Listens for messages that arrive while the page is visible (the worker shows a system notification
 * when no page is). The worker posts them to the page itself (`FOREGROUND_PUSH_TYPE`); Firebase's
 * `onMessage` is not used because it only hears the Firebase SDK's own worker. Loads no Firebase code.
 */
export async function onForegroundPush(
    callback: (message: ForegroundPush) => void,
): Promise<() => void> {
    const container = navigator.serviceWorker
    const listener = (event: MessageEvent) => {
        if (!isForegroundPushMessage(event.data)) return
        callback({
            title: typeof event.data.title === 'string' ? event.data.title : '',
            body: typeof event.data.body === 'string' ? event.data.body : '',
        })
    }
    container.addEventListener('message', listener)
    // Messages from a worker that does not control this page are queued until this is called.
    container.startMessages()
    return () => container.removeEventListener('message', listener)
}
