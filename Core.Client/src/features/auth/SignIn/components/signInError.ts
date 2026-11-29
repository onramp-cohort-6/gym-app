const INVALID_CREDENTIALS_MESSAGE = 'Email or password is incorrect.'
const BACKEND_INVALID_CREDENTIALS_MESSAGE = 'invalid email or password.'

export function signInFailureMessage(message: string): string {
    if (message.trim().toLowerCase() === BACKEND_INVALID_CREDENTIALS_MESSAGE) {
        return INVALID_CREDENTIALS_MESSAGE
    }
    return message || 'Unable to sign in.'
}

export function handleSignInFailure(
    message: string,
    handlers: {
        setMessage?: (message: string) => void
        clearPassword: () => void
    },
): void {
    handlers.setMessage?.(signInFailureMessage(message))
    handlers.clearPassword()
}
