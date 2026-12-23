import type { INotification } from '@/domain/interfaces/INotification'

/**
 * Events of the notification hub (`docs/gym/api-contract.md`, "SignalR
 * events"). They are hints: a page re-reads through the API, which stays the
 * source of truth.
 */
export interface GymHubEvents {
    'message.created': {
        conversationId: string
        messageId: string
        senderUserId: string
    }
    'message.deleted': {
        conversationId: string
        messageId: string
        status: string
    }
    'conversation.read': {
        conversationId: string
        userId: string
        lastReadAt: string
    }
    'post.created': { postId: string; type: string; authorUserId: string }
    'post.hidden': { postId: string }
    'comment.created': {
        postId: string
        commentId: string
        parentCommentId: string | null
    }
    'media.ready': {
        mediaAssetId: string
        status: string
        failureReason: string | null
    }
}

export interface RealtimeEvents extends GymHubEvents {
    'notification.new': INotification
    'notification.deleted': string
    /** The connection is back after a drop or a failed first connect. Events
     *  sent meanwhile are lost, so a page that shows live data must re-read
     *  it. */
    reconnected: undefined
}

export type RealtimeEventName = keyof RealtimeEvents

/** Forwarded to subscribers as received. A Record, so an event added to the
 *  contract type above cannot be forgotten here. */
const GYM_HUB_EVENTS: Record<keyof GymHubEvents, true> = {
    'message.created': true,
    'message.deleted': true,
    'conversation.read': true,
    'post.created': true,
    'post.hidden': true,
    'comment.created': true,
    'media.ready': true,
}

export const GYM_HUB_EVENT_NAMES = Object.keys(
    GYM_HUB_EVENTS,
) as (keyof GymHubEvents)[]

type Listener = (payload: unknown) => void

const listeners = new Map<RealtimeEventName, Set<Listener>>()

export function onRealtimeEvent<K extends RealtimeEventName>(
    name: K,
    listener: (payload: RealtimeEvents[K]) => void,
): () => void {
    const entry = listener as Listener
    const set = listeners.get(name) ?? new Set<Listener>()
    listeners.set(name, set)
    set.add(entry)
    return () => {
        set.delete(entry)
    }
}

/** Called by the hub connection only. One failing listener never stops the
 *  others. */
export function emitRealtimeEvent<K extends RealtimeEventName>(
    name: K,
    payload: RealtimeEvents[K],
): void {
    listeners.get(name)?.forEach((listener) => {
        try {
            listener(payload)
        } catch (error) {
            console.error(`[realtime] ${name} listener failed`, error)
        }
    })
}
