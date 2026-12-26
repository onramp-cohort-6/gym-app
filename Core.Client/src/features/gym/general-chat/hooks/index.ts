import { createElement, useCallback, useEffect, useRef, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { NotFoundError, NotImplementedError } from '@/core'
import { Notification, toast } from '@/kit/ui'
import {
    apiGetConversationMessages,
    apiGetGeneralConversation,
    apiHideMessage,
    apiRestoreMessage,
} from '@/infrastructure/api/gym/chatModerationApi'
import { showApiErrorToast } from '@/utils/apiErrorToast'
import type { ChatMessageDto } from '@/infrastructure/api/gym/chatModerationApi'
import type { GeneralChatState, LoadStatus } from '../interfaces'

const PAGE_SIZE = 50

interface Thread {
    channelId: string
    channelName: string | null
    messages: ChatMessageDto[]
    nextCursor: string | null
    /** How many cursor pages are loaded, so a reload keeps the same depth. */
    pages: number
}

const showSuccess = (title: string) =>
    toast.push(createElement(Notification, { title, type: 'success' }), {
        placement: 'top-center',
    })

/** The newest `pages` pages of the General channel, or null when there is no channel. */
async function readThread(pages: number): Promise<Thread | null> {
    const channel = await apiGetGeneralConversation()
    if (!channel) return null

    const messages: ChatMessageDto[] = []
    let cursor: string | undefined
    let nextCursor: string | null = null
    let loaded = 0
    do {
        const page = await apiGetConversationMessages(channel.id, {
            cursor,
            take: PAGE_SIZE,
        })
        messages.push(...page.items)
        nextCursor = page.nextCursor
        cursor = page.nextCursor ?? undefined
        loaded += 1
    } while (cursor && loaded < pages)

    return {
        channelId: channel.id,
        channelName: channel.name,
        messages,
        nextCursor,
        pages: loaded,
    }
}

export default function useGeneralChat(): GeneralChatState {
    const { t } = useTranslation()
    const [status, setStatus] = useState<LoadStatus>('loading')
    const [thread, setThread] = useState<Thread | null>(null)
    const [isRefreshing, setIsRefreshing] = useState(false)
    const [isLoadingOlder, setIsLoadingOlder] = useState(false)
    const [hiding, setHiding] = useState<ChatMessageDto | null>(null)
    // Kept apart from `hiding` so the dialog keeps its content while it closes.
    const [isHideOpen, setIsHideOpen] = useState(false)
    const [reason, setReason] = useState('')
    const [isSaving, setIsSaving] = useState(false)
    const [restoringId, setRestoringId] = useState<string | null>(null)
    const pagesRef = useRef(1)
    // Every full load bumps this; an answer from an older load is dropped.
    const loadId = useRef(0)
    const inFlight = useRef(false)
    const isLoadingThread = useRef(false)

    const load = useCallback(async () => {
        const id = ++loadId.current
        isLoadingThread.current = true
        setIsRefreshing(true)
        setIsLoadingOlder(false)
        try {
            const next = await readThread(pagesRef.current)
            if (id !== loadId.current) return
            setThread(next)
            pagesRef.current = next?.pages ?? 1
            setStatus(next ? 'ready' : 'noChannel')
        } catch (error) {
            if (id !== loadId.current) return
            if (error instanceof NotImplementedError) {
                setStatus('unavailable')
            } else {
                // Keep what is on screen; only a first load has nothing to show.
                setStatus((current) =>
                    current === 'ready' ? current : 'error',
                )
                showApiErrorToast(error, t('gym.generalChat.loadFailed'))
            }
        } finally {
            if (id === loadId.current) {
                isLoadingThread.current = false
                setIsRefreshing(false)
            }
        }
    }, [t])

    useEffect(() => {
        void load()
        return () => {
            loadId.current += 1
        }
    }, [load])

    const refresh = useCallback(() => {
        setStatus((current) => (current === 'ready' ? current : 'loading'))
        void load()
    }, [load])

    const loadOlder = useCallback(async () => {
        if (!thread?.nextCursor || isLoadingOlder) return
        const id = loadId.current
        setIsLoadingOlder(true)
        try {
            const page = await apiGetConversationMessages(thread.channelId, {
                cursor: thread.nextCursor,
                take: PAGE_SIZE,
            })
            if (id !== loadId.current) return
            pagesRef.current += 1
            setThread(
                (current) =>
                    current && {
                        ...current,
                        messages: [...current.messages, ...page.items],
                        nextCursor: page.nextCursor,
                        pages: current.pages + 1,
                    },
            )
        } catch (error) {
            if (id === loadId.current) {
                showApiErrorToast(error, t('gym.generalChat.loadFailed'))
            }
        } finally {
            if (id === loadId.current) setIsLoadingOlder(false)
        }
    }, [thread, isLoadingOlder, t])

    const patchMessage = useCallback(
        (messageId: string, patch: Partial<ChatMessageDto>) =>
            setThread(
                (current) =>
                    current && {
                        ...current,
                        messages: current.messages.map((m) =>
                            m.id === messageId ? { ...m, ...patch } : m,
                        ),
                    },
            ),
        [],
    )

    const askHide = useCallback((message: ChatMessageDto) => {
        setHiding(message)
        setReason('')
        setIsHideOpen(true)
    }, [])

    const cancelHide = useCallback(() => {
        if (!inFlight.current) setIsHideOpen(false)
    }, [])

    const confirmHide = useCallback(async () => {
        const text = reason.trim()
        if (!hiding || !text || inFlight.current) return
        inFlight.current = true
        setIsSaving(true)
        try {
            const result = await apiHideMessage(hiding.id, { reason: text })
            patchMessage(result.id, { status: result.status, body: '' })
            // A load already running may carry the old state; read again.
            if (isLoadingThread.current) void load()
            setIsHideOpen(false)
            showSuccess(t('gym.generalChat.hidden'))
        } catch (error) {
            showApiErrorToast(error, t('gym.generalChat.hideFailed'))
            if (error instanceof NotFoundError) {
                setIsHideOpen(false)
                void load()
            }
        } finally {
            inFlight.current = false
            setIsSaving(false)
        }
    }, [hiding, reason, patchMessage, load, t])

    const restore = useCallback(
        async (message: ChatMessageDto) => {
            if (inFlight.current) return
            inFlight.current = true
            setRestoringId(message.id)
            try {
                const result = await apiRestoreMessage(message.id)
                patchMessage(result.id, { status: result.status })
                // The text of a hidden message is not sent, so read it again.
                await load()
                showSuccess(t('gym.generalChat.restored'))
            } catch (error) {
                showApiErrorToast(error, t('gym.generalChat.restoreFailed'))
                if (error instanceof NotFoundError) void load()
            } finally {
                inFlight.current = false
                setRestoringId(null)
            }
        },
        [patchMessage, load, t],
    )

    return {
        status,
        channelName: thread?.channelName ?? null,
        messages: thread?.messages ?? [],
        hasOlder: !!thread?.nextCursor,
        isLoadingOlder,
        isRefreshing,
        hiding,
        isHideOpen,
        reason,
        isSaving,
        restoringId,
        refresh,
        loadOlder,
        askHide,
        setReason,
        cancelHide,
        confirmHide,
        restore,
    }
}
