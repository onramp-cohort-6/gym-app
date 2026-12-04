export interface GoogleContinueProps {
    text: 'signin_with' | 'signup_with' | 'continue_with'
    /** Shows a failure (Google refused, script blocked) in the page's alert. */
    setMessage?: (message: string) => void
}

export interface GoogleSignInButtonProps {
    /** The public Google Web client id from `GET /settings` (`googleClientId`). */
    clientId: string
    /** Called with the Google ID token and the nonce it was requested with, once the person has chosen a Google account. */
    onCredential: (idToken: string, nonce: string) => void
    /** Called when Google's script cannot be loaded (blocked, offline). */
    onLoadError?: (message: string) => void
    /** Button caption variant; defaults to "Continue with Google". */
    text?: 'signin_with' | 'signup_with' | 'continue_with'
    className?: string
}
