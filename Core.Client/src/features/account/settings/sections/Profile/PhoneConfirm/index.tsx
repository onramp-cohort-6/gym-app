import Button from '@/kit/ui/Button'
import Input from '@/kit/ui/Input'
import usePhoneConfirm from './hooks'
import type { PhoneConfirmProps } from './interfaces'

/**
 * Confirm step of one phone number (Phase 6): text a code, then enter it. Rendered by the phone-numbers
 * list only while the SMS capability is on, so nothing here runs against an inactive service.
 */
const PhoneConfirm = (props: PhoneConfirmProps) => {
    const state = usePhoneConfirm(props)

    if (state.step === 'idle') {
        return (
            <Button
                type="button"
                size="sm"
                variant="default"
                loading={state.isSending}
                onClick={state.onSendCode}
            >
                Confirm
            </Button>
        )
    }

    return (
        <div className="flex items-center gap-2">
            <Input
                size="sm"
                className="w-28"
                inputMode="numeric"
                maxLength={6}
                placeholder="6-digit code"
                value={state.code}
                onChange={(e) => state.onCodeChange(e.target.value)}
            />
            <Button
                type="button"
                size="sm"
                variant="solid"
                loading={state.isConfirming}
                disabled={state.code.length !== 6}
                onClick={state.onConfirm}
            >
                Confirm
            </Button>
            <Button
                type="button"
                size="sm"
                variant="plain"
                loading={state.isSending}
                disabled={state.cooldownSeconds > 0}
                onClick={state.onSendCode}
            >
                {state.cooldownSeconds > 0
                    ? `Resend (${state.cooldownSeconds}s)`
                    : 'Resend'}
            </Button>
        </div>
    )
}

export default PhoneConfirm
