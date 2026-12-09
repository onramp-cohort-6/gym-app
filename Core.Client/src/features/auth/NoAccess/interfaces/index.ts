export interface NoAccessState {
    /** True while the signed-in session without dashboard access is being ended. */
    isSigningOut: boolean
    /** Sends the person to the sign-in page (for a different account). */
    signInAgain: () => void
}

export interface NoAccessMessageProps {
    /** Sends the person to the sign-in page (for a different account). */
    onSignInAgain: () => void
}
