export interface PhoneConfirmProps {
    /** The (not yet confirmed) number the code is texted to. */
    phoneNumberId: string
    /** Called once the backend accepted the code, so the list can show the number as confirmed. */
    onConfirmed: () => void
}

export interface PhoneConfirmState {
    /** `idle` until a code was requested, then `codeSent` (the code field is shown). */
    step: 'idle' | 'codeSent'
    code: string
    onCodeChange: (value: string) => void
    isSending: boolean
    isConfirming: boolean
    /** Seconds until another code may be requested; 0 when allowed. */
    cooldownSeconds: number
    onSendCode: () => Promise<void>
    onConfirm: () => Promise<void>
}
