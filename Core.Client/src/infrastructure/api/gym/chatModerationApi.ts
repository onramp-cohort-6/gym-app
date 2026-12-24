import type { CursorPage, CursorParams } from '../utils/paging'
import { call } from './call'
import type { GymSchema } from './call'

/** M8 General channel, staff side: reading the channel and hiding or restoring its messages. */

export type ChatMessageDto = GymSchema<'ChatMessageDto'>
export type ConversationListItemDto = GymSchema<'ConversationListItemDto'>
export type MessageModerationResultDto = GymSchema<'MessageModerationResultDto'>
export type HideMessageRequest = GymSchema<'HideMessageRequest'>

/** The gym's General channel, or null when there is none for this user. */
export async function apiGetGeneralConversation(): Promise<ConversationListItemDto | null> {
    const page = await call('get', '/api/v1/conversations', {
        query: { type: 'General', take: 1 },
    })
    return page.items[0] ?? null
}

/** Newest first. */
export function apiGetConversationMessages(
    id: string,
    query: CursorParams = {},
): Promise<CursorPage<ChatMessageDto>> {
    return call('get', '/api/v1/conversations/{id}/messages', {
        params: { id },
        query,
    })
}

export function apiHideMessage(
    id: string,
    body: HideMessageRequest,
): Promise<MessageModerationResultDto> {
    return call('post', '/api/v1/moderation/messages/{id}/hide', {
        params: { id },
        body,
    })
}

export function apiRestoreMessage(
    id: string,
): Promise<MessageModerationResultDto> {
    return call('post', '/api/v1/moderation/messages/{id}/restore', {
        params: { id },
    })
}
