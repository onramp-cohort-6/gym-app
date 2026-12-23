import { createElement, useCallback, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { ConflictError, NotFoundError, NotImplementedError } from '@/core'
import { Notification, toast } from '@/kit/ui'
import { apiSetMemberContentHidden } from '@/infrastructure/api/gym/gymAdminApi'
import {
    PERMISSION,
    PLATFORM_ADMIN_AUTHORITY,
} from '@/domain/constants/permissions.constant'
import { useSessionUser } from '@/store/authStore'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type {
    ContentHiddenDto,
    GymMemberDetailDto,
} from '@/infrastructure/api/gym/gymAdminApi'
import type { LeaveChoice, LeaveChoiceState } from '../interfaces'

const showToast = (title: string, type: 'success' | 'danger') =>
    toast.push(createElement(Notification, { title, type }), {
        placement: 'top-center',
    })

/**
 * The gym's side of the leave choice (M1.7): hide or keep what a former member posted. No route reads the
 * current value, so only the answer of the last save is shown.
 */
export default function useLeaveChoice(
    member: GymMemberDetailDto | null,
    reload: () => void,
): LeaveChoiceState {
    const { t } = useTranslation()
    const authority = useSessionUser((state) => state.user.authority)
    const [pending, setPending] = useState<LeaveChoice>('hide')
    // Kept apart from `pending` so the dialog keeps its wording while it closes.
    const [isConfirmOpen, setIsConfirmOpen] = useState(false)
    const [isSaving, setIsSaving] = useState(false)
    const [saved, setSaved] = useState<ContentHiddenDto | null>(null)
    const inFlight = useRef(false)

    const userId = member?.userId
    const canChoose =
        member?.status === 'Left' &&
        !!(
            authority?.includes(PLATFORM_ADMIN_AUTHORITY) ||
            authority?.includes(PERMISSION.usersManage)
        )

    const ask = useCallback((choice: LeaveChoice) => {
        setPending(choice)
        setIsConfirmOpen(true)
    }, [])

    const cancel = useCallback(() => {
        if (!inFlight.current) setIsConfirmOpen(false)
    }, [])

    const confirm = useCallback(async () => {
        if (!userId || inFlight.current) return
        inFlight.current = true
        setIsSaving(true)
        try {
            const data = await apiSetMemberContentHidden(
                userId,
                pending === 'hide',
            )
            setSaved(data)
            showToast(t('gym.memberDetails.leaveChoice.saved'), 'success')
        } catch (error) {
            // Rejoined or removed since the page loaded: read the member again.
            if (error instanceof ConflictError) {
                showToast(t('gym.memberDetails.leaveChoice.notLeft'), 'danger')
                reload()
            } else if (error instanceof NotFoundError) {
                reload()
            } else if (error instanceof NotImplementedError) {
                showToast(
                    t('gym.memberDetails.leaveChoice.unavailable'),
                    'danger',
                )
            } else {
                showApiErrorToast(
                    error,
                    t('gym.memberDetails.leaveChoice.failed'),
                )
            }
        } finally {
            setIsConfirmOpen(false)
            inFlight.current = false
            setIsSaving(false)
        }
    }, [userId, pending, reload, t])

    return {
        canChoose,
        contentHidden:
            saved && saved.userId === userId ? saved.contentHidden : null,
        pending,
        isConfirmOpen,
        isSaving,
        ask,
        cancel,
        confirm,
    }
}
