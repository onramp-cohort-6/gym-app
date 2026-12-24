import { useCallback, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import Notification from '@/kit/ui/Notification'
import toast from '@/kit/ui/toast'
import {
    apiHideComment,
    apiHidePost,
    apiRestoreComment,
    apiRestorePost,
} from '@/infrastructure/api/gym/feedModerationApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type { ModeratedContentDto } from '@/infrastructure/api/gym/feedModerationApi'
import type { FeedModerationState } from '../interfaces'

const showSuccess = (title: string) =>
    toast.push(<Notification title={title} type="success" />, {
        placement: 'top-center',
    })

/** Hiding (with a reason) and restoring one item. Reels and stories are posts to the server. */
export default function useModerationActions(
    reload: () => void,
): Pick<
    FeedModerationState,
    'hideDialog' | 'askHide' | 'restoringId' | 'restore'
> {
    const { t } = useTranslation()
    const [item, setItem] = useState<ModeratedContentDto | null>(null)
    const [isOpen, setIsOpen] = useState(false)
    const [reason, setReason] = useState('')
    const [isSaving, setIsSaving] = useState(false)
    const [restoringId, setRestoringId] = useState<string | null>(null)
    // A fast double click is ignored while a request runs; state alone updates too late.
    const inFlight = useRef(false)

    const askHide = useCallback((next: ModeratedContentDto) => {
        setItem(next)
        setReason('')
        setIsOpen(true)
    }, [])

    const cancel = useCallback(() => {
        if (!inFlight.current) setIsOpen(false)
    }, [])

    const confirm = useCallback(async () => {
        const text = reason.trim()
        if (!item || !text || inFlight.current) return
        inFlight.current = true
        setIsSaving(true)
        try {
            const hide = item.type === 'Comment' ? apiHideComment : apiHidePost
            await hide(item.id, { reason: text })
            setIsOpen(false)
            showSuccess(t('gym.feedModeration.hidden'))
            reload()
        } catch (error) {
            // The dialog stays open with the reason, so nothing is lost.
            showApiErrorToast(error, t('gym.feedModeration.hideFailed'))
        } finally {
            inFlight.current = false
            setIsSaving(false)
        }
    }, [item, reason, reload, t])

    const restore = useCallback(
        async (target: ModeratedContentDto) => {
            if (inFlight.current) return
            inFlight.current = true
            setRestoringId(target.id)
            try {
                const send =
                    target.type === 'Comment'
                        ? apiRestoreComment
                        : apiRestorePost
                await send(target.id, { reason: null })
                showSuccess(t('gym.feedModeration.restored'))
                reload()
            } catch (error) {
                showApiErrorToast(error, t('gym.feedModeration.restoreFailed'))
            } finally {
                inFlight.current = false
                setRestoringId(null)
            }
        },
        [reload, t],
    )

    return {
        hideDialog: {
            isOpen,
            item,
            reason,
            isSaving,
            setReason,
            cancel,
            confirm,
        },
        askHide,
        restoringId,
        restore,
    }
}
