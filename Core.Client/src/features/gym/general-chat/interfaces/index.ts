import type { ChatMessageDto } from '@/infrastructure/api/gym/chatModerationApi'

/**
 * `noChannel`: the gym has no General channel. `unavailable`: the server has no real answer for this route
 * yet (501).
 */
export type LoadStatus =
    'loading' | 'ready' | 'noChannel' | 'unavailable' | 'error'

export interface GeneralChatState {
    status: LoadStatus
    channelName: string | null
    messages: ChatMessageDto[]
    hasOlder: boolean
    isLoadingOlder: boolean
    isRefreshing: boolean
    /** The message waiting for a hide reason. */
    hiding: ChatMessageDto | null
    isHideOpen: boolean
    reason: string
    isSaving: boolean
    /** The message being restored. */
    restoringId: string | null
    refresh: () => void
    loadOlder: () => void
    askHide: (message: ChatMessageDto) => void
    setReason: (reason: string) => void
    cancelHide: () => void
    confirmHide: () => void
    restore: (message: ChatMessageDto) => void
}

export interface MessageListProps {
    messages: ChatMessageDto[]
    restoringId: string | null
    onHide: (message: ChatMessageDto) => void
    onRestore: (message: ChatMessageDto) => void
}

export interface MessageRowProps {
    message: ChatMessageDto
    isRestoring: boolean
    isRestoreDisabled: boolean
    onHide: (message: ChatMessageDto) => void
    onRestore: (message: ChatMessageDto) => void
}

export interface HideDialogProps {
    isOpen: boolean
    message: ChatMessageDto | null
    reason: string
    isSaving: boolean
    onReasonChange: (reason: string) => void
    onCancel: () => void
    onConfirm: () => void
}
