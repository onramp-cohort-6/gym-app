import { useState } from 'react'
import Alert from '@/kit/ui/Alert'
import Switcher from '@/kit/ui/Switcher'
import ConfirmDialog from '@/kit/shared/ConfirmDialog'
import type { SignInGateState } from '../../interfaces'

/**
 * Switch for the sign-in email verification gate. Off by default on purpose: while it is on, every user
 * whose email is unverified is blocked from the whole app until they verify, so it must only be turned on
 * once the verification screen is live and existing users were told.
 */
const SignInGateSection = ({
    gateSettingsLoaded,
    verificationRequired,
    gateOn,
    isGateSaving,
    setSignInGate,
}: SignInGateState) => {
    const [confirming, setConfirming] = useState(false)

    const onToggle = (next: boolean) => {
        if (next) setConfirming(true)
        else void setSignInGate(false)
    }

    return (
        <div>
            {!verificationRequired && gateSettingsLoaded && (
                <Alert showIcon className="mb-4" type="info">
                    Email verification is switched off for the platform, so this
                    setting has no effect until it is turned on.
                </Alert>
            )}
            <Alert showIcon className="mb-4" type="warning">
                Turn this on only after the email service works (send a test
                email first) and existing users know they will be asked for a
                code. Switching it off lets everyone back in immediately.
            </Alert>
            <Switcher
                checked={gateOn}
                disabled={!gateSettingsLoaded || isGateSaving}
                isLoading={isGateSaving}
                onChange={(_, e) => {
                    // Switcher reports the OLD value; read the new one from the event.
                    onToggle(e.target.checked)
                }}
            />
            <ConfirmDialog
                isOpen={confirming}
                type="warning"
                title="Require verification at sign-in?"
                confirmText="Turn on"
                cancelText="Cancel"
                onClose={() => setConfirming(false)}
                onCancel={() => setConfirming(false)}
                onConfirm={() => {
                    setConfirming(false)
                    void setSignInGate(true)
                }}
            >
                <p>
                    Every user with an unverified email will be blocked from the
                    app until they verify it. Make sure the email service is
                    working and the verification screen is live.
                </p>
            </ConfirmDialog>
        </div>
    )
}

export default SignInGateSection
