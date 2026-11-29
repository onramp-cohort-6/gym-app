import { createElement, useState } from 'react'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import { showFeatureAwareErrorToast as showErrorToast } from '@/utils/featureDisabled'
import { apiSendTestEmail } from '@/infrastructure/api/accountApi'
import type { SendTestEmailPayload } from '@/domain/interfaces/IAccountSettings'

export interface SendTestEmailState {
    sending: boolean
    send: (payload: SendTestEmailPayload) => Promise<void>
}

/** Sends a test email and shows the result as a toast. */
export const useSendTestEmail = (integrationId: string): SendTestEmailState => {
    const [sending, setSending] = useState(false)

    const send = async (payload: SendTestEmailPayload) => {
        setSending(true)
        try {
            const res = await apiSendTestEmail(integrationId, payload)
            if (res.data?.success) {
                toast.push(
                    createElement(Notification, {
                        title: 'Test email sent — check the inbox',
                        type: 'success',
                    }),
                    { placement: 'top-center' },
                )
            } else {
                toast.push(
                    createElement(
                        Notification,
                        { title: 'Test email failed', type: 'danger' },
                        res.data?.error ?? 'Unknown error',
                    ),
                    { placement: 'top-center' },
                )
            }
        } catch (error) {
            showErrorToast(error, 'Unable to send test email')
        } finally {
            setSending(false)
        }
    }

    return { sending, send }
}
