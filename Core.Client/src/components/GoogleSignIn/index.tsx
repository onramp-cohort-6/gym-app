import { useEffect, useRef } from 'react'
import { createGoogleNonce, loadGoogleIdentity } from './googleIdentity'
import type { GoogleSignInButtonProps } from './interfaces'

/**
 * Google's own "Continue with Google" button (Google Identity Services renders it, so branding and the account
 * chooser stay Google's). Render it ONLY when the public settings report `googleSignIn: true`: mounting it is
 * what loads Google's script.
 */
const GoogleSignInButton = ({
    clientId,
    onCredential,
    onLoadError,
    text = 'continue_with',
    className,
}: GoogleSignInButtonProps) => {
    const holder = useRef<HTMLDivElement>(null)
    // The latest callbacks without re-initialising Google on every render.
    const handlers = useRef({ onCredential, onLoadError })
    useEffect(() => {
        handlers.current = { onCredential, onLoadError }
    })

    useEffect(() => {
        let cancelled = false
        // One nonce per mount: Google copies it into the ID token, the backend compares it.
        const nonce = createGoogleNonce()
        loadGoogleIdentity()
            .then((google) => {
                const parent = holder.current
                if (cancelled || !parent) return
                google.initialize({
                    client_id: clientId,
                    nonce,
                    callback: (response) => {
                        if (response.credential)
                            handlers.current.onCredential(
                                response.credential,
                                nonce,
                            )
                    },
                })
                parent.innerHTML = ''
                google.renderButton(parent, {
                    type: 'standard',
                    theme: 'outline',
                    size: 'large',
                    text,
                    shape: 'rectangular',
                    logo_alignment: 'left',
                    // GIS accepts 200-400 px; fill the column up to that.
                    width: Math.min(400, Math.max(200, parent.clientWidth)),
                })
            })
            .catch((error: Error) => {
                if (!cancelled) handlers.current.onLoadError?.(error.message)
            })
        return () => {
            cancelled = true
        }
    }, [clientId, text])

    return <div ref={holder} className={className} />
}

export default GoogleSignInButton
