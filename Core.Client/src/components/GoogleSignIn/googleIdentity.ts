/**
 * Google Identity Services (GIS) loader and the slice of its API this app uses.
 *
 * The script is fetched ONLY when a Google button is about to render, and the button renders only when the
 * public `GET /settings` reports `googleSignIn: true`. With no Google client id configured (the default) this
 * module is never called, so no request to Google is ever made.
 */

const GSI_SRC = 'https://accounts.google.com/gsi/client'

export interface GoogleCredentialResponse {
    /** The Google ID token (a JWT), sent to our backend which validates it. */
    credential?: string
}

export interface GoogleButtonConfig {
    type: 'standard'
    theme: 'outline' | 'filled_blue' | 'filled_black'
    size: 'large' | 'medium' | 'small'
    text: 'signin_with' | 'signup_with' | 'continue_with'
    shape: 'rectangular' | 'pill'
    logo_alignment: 'left' | 'center'
    width: number
}

export interface GoogleIdentity {
    initialize: (config: {
        client_id: string
        /** Echoed by Google in the ID token's `nonce` claim; the backend requires it to match. */
        nonce?: string
        callback: (response: GoogleCredentialResponse) => void
        ux_mode?: 'popup'
    }) => void
    renderButton: (parent: HTMLElement, options: GoogleButtonConfig) => void
}

interface GoogleWindow extends Window {
    google?: { accounts?: { id?: GoogleIdentity } }
}

let pending: Promise<GoogleIdentity> | null = null

const current = (): GoogleIdentity | undefined =>
    (window as GoogleWindow).google?.accounts?.id

/** Loads the GIS script once and resolves with its `accounts.id` API; rejects when it cannot be loaded. */
export function loadGoogleIdentity(): Promise<GoogleIdentity> {
    const ready = current()
    if (ready) return Promise.resolve(ready)
    if (pending) return pending

    pending = new Promise<GoogleIdentity>((resolve, reject) => {
        const script = document.createElement('script')
        script.src = GSI_SRC
        script.async = true
        script.defer = true
        script.onload = () => {
            const api = current()
            if (api) resolve(api)
            else {
                pending = null
                reject(new Error('Google sign-in did not initialise'))
            }
        }
        script.onerror = () => {
            pending = null
            script.remove()
            reject(new Error('Google sign-in could not be loaded'))
        }
        document.head.appendChild(script)
    })
    return pending
}

/**
 * A fresh random nonce (16 random bytes, base64url, 22 characters). It is handed to Google Identity Services and
 * posted to our backend with the ID token, which refuses a token whose `nonce` claim differs. It is never stored.
 */
export function createGoogleNonce(): string {
    const bytes = crypto.getRandomValues(new Uint8Array(16))
    let binary = ''
    bytes.forEach((b) => {
        binary += String.fromCharCode(b)
    })
    return btoa(binary)
        .replace(/\+/g, '-')
        .replace(/\//g, '_')
        .replace(/=+$/, '')
}
