/**
 * Firebase web configuration, read from `VITE_FIREBASE_*` at build time (see `.env.example`).
 * Every value is public client configuration, not a secret. Nothing here imports the Firebase SDK:
 * the SDK is loaded lazily by `@/infrastructure/push/webPush` only after the user asks to enable push.
 */
const FirebaseConfig = {
    apiKey: import.meta.env.VITE_FIREBASE_API_KEY,
    authDomain: import.meta.env.VITE_FIREBASE_AUTH_DOMAIN,
    projectId: import.meta.env.VITE_FIREBASE_PROJECT_ID,
    storageBucket: import.meta.env.VITE_FIREBASE_STORAGE_BUCKET,
    messagingSenderId: import.meta.env.VITE_FIREBASE_MESSAGING_SENDER_ID,
    appId: import.meta.env.VITE_FIREBASE_APP_ID,
}

/** The Web Push certificate key pair's public key (Firebase console, Cloud Messaging). Optional. */
export const FIREBASE_VAPID_KEY: string | undefined =
    import.meta.env.VITE_FIREBASE_VAPID_KEY || undefined

/** True when the values the messaging SDK needs are all present in this build. */
export const isFirebaseConfigured = (): boolean =>
    Boolean(
        FirebaseConfig.apiKey &&
        FirebaseConfig.projectId &&
        FirebaseConfig.messagingSenderId &&
        FirebaseConfig.appId,
    )

export default FirebaseConfig
