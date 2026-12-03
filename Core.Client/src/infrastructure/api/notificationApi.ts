import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'
import { normalizeList } from './utils/normalizeList'
import type {
    INotification,
    INotificationPage,
    ISentNotification,
    ISentNotificationDetail,
    SendNotificationInput,
    NotificationFilter,
    NotificationType,
    TargetScope,
} from '@/domain/interfaces/INotification'

/**
 * This backend serializes enums as numbers (no JsonStringEnumConverter):
 * `type` is Info 0 / Success 1 / Warning 2 / Error 3 / Announcement 4 and
 * `targeting.scope` / `targetScope` is All 0 / ByWorkspace 1 / ByUser 2.
 * `channels` is already a flags number on both sides — never mapped.
 *
 * The app keeps string unions (`NotificationType`, `TargetScope`) — these
 * mappers are the only place the two vocabularies meet. Strings are
 * accepted on the way in (defensive); only numbers ever go out.
 */
const TYPE_TO_WIRE: Record<NotificationType, number> = {
    Info: 0,
    Success: 1,
    Warning: 2,
    Error: 3,
    Announcement: 4,
}

const TYPE_FROM_WIRE: readonly NotificationType[] = [
    'Info',
    'Success',
    'Warning',
    'Error',
    'Announcement',
]

const SCOPE_TO_WIRE: Record<TargetScope, number> = {
    All: 0,
    ByWorkspace: 1,
    ByUser: 2,
}

const SCOPE_FROM_WIRE: readonly TargetScope[] = ['All', 'ByWorkspace', 'ByUser']

type NotificationTypeWire = number | NotificationType
type TargetScopeWire = number | TargetScope

export interface NotificationWire extends Omit<INotification, 'type'> {
    type: NotificationTypeWire
}

interface NotificationPageWire extends Omit<INotificationPage, 'items'> {
    items: NotificationWire[]
}

interface SentNotificationWire extends Omit<
    ISentNotification,
    'type' | 'targetScope'
> {
    type: NotificationTypeWire
    targetScope: TargetScopeWire
}

interface SentNotificationDetailWire extends Omit<
    ISentNotificationDetail,
    'type' | 'targetScope' | 'recipientCount'
> {
    type: NotificationTypeWire
    targetScope: TargetScopeWire
    /** Wire name for ISentNotificationDetail.recipientCount — the detail
     * payload uses `totalRecipients`, not `recipientCount`. */
    totalRecipients: number
    /** Tolerated from older payload shapes; `totalRecipients` wins. */
    recipientCount?: number
}

function toAppType(type: NotificationTypeWire): NotificationType {
    if (typeof type === 'string') return type
    return TYPE_FROM_WIRE[type] ?? 'Info'
}

function toWireType(type: NotificationType): number {
    return TYPE_TO_WIRE[type]
}

function toAppScope(scope: TargetScopeWire): TargetScope {
    if (typeof scope === 'string') return scope
    return SCOPE_FROM_WIRE[scope] ?? 'All'
}

function toWireScope(scope: TargetScope): number {
    return SCOPE_TO_WIRE[scope]
}

/** `notification.new` SignalR payloads arrive in the same wire shape (a
 * numeric `type`) — the hub maps them through this before they hit the app. */
export function toAppNotification(wire: NotificationWire): INotification {
    return { ...wire, type: toAppType(wire.type) }
}

function toSentNotification(wire: SentNotificationWire): ISentNotification {
    return {
        ...wire,
        type: toAppType(wire.type),
        targetScope: toAppScope(wire.targetScope),
    }
}

function toSentNotificationDetail(
    wire: SentNotificationDetailWire,
): ISentNotificationDetail {
    const { totalRecipients, recipientCount, ...rest } = wire
    return {
        ...rest,
        type: toAppType(wire.type),
        targetScope: toAppScope(wire.targetScope),
        recipientCount: totalRecipients ?? recipientCount ?? 0,
    }
}

export interface NotificationListParams {
    page?: number
    pageSize?: number
    filter?: NotificationFilter
    type?: string
}

export async function apiGetNotifications(params: NotificationListParams = {}) {
    const qs = new URLSearchParams()
    if (params.page) qs.set('page', String(params.page))
    if (params.pageSize) qs.set('pageSize', String(params.pageSize))
    if (params.filter) qs.set('filter', params.filter)
    if (params.type) qs.set('type', params.type)

    const raw = await apiClient.get<NotificationPageWire>(
        `${endpointConfig.notifications}?${qs.toString()}`,
    )
    const result = handleResponse<ApiResponse<NotificationPageWire>>(raw)
    return {
        ...result,
        data: result.data
            ? {
                  ...result.data,
                  items: normalizeList(result.data.items).map(
                      toAppNotification,
                  ),
              }
            : result.data,
    }
}

export async function apiGetUnreadCount() {
    const raw = await apiClient.get<{ count: number }>(
        endpointConfig.notificationsUnreadCount,
    )
    return handleResponse<ApiResponse<{ count: number }>>(raw)
}

export async function apiMarkRead(id: string) {
    const raw = await apiClient.put<void>(endpointConfig.notificationRead(id))
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiMarkAllRead() {
    const raw = await apiClient.put<void>(endpointConfig.notificationsReadAll)
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiArchiveNotification(id: string) {
    const raw = await apiClient.put<void>(
        endpointConfig.notificationArchive(id),
    )
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiDeleteNotification(id: string) {
    const raw = await apiClient.del<void>(endpointConfig.notificationById(id))
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiSendNotification(data: SendNotificationInput) {
    const { targeting, type, ...rest } = data
    const raw = await apiClient.post<string>(endpointConfig.notificationsSend, {
        ...rest,
        type: toWireType(type),
        targeting: {
            scope: toWireScope(targeting.scope),
            workspaceIds: targeting.workspaceIds,
            userIds: targeting.userIds,
        },
    })
    return handleResponse<ApiResponse<string>>(raw)
}

export async function apiGetSentNotifications() {
    const raw = await apiClient.get<SentNotificationWire[]>(
        endpointConfig.notificationsSent,
    )
    const result = handleResponse<ApiResponse<SentNotificationWire[]>>(raw)
    return {
        ...result,
        data: normalizeList(result.data).map(toSentNotification),
    }
}

export async function apiGetSentNotificationDetail(id: string) {
    const raw = await apiClient.get<SentNotificationDetailWire>(
        endpointConfig.notificationsSentById(id),
    )
    const result = handleResponse<ApiResponse<SentNotificationDetailWire>>(raw)
    return {
        ...result,
        data: result.data ? toSentNotificationDetail(result.data) : result.data,
    }
}

export async function apiDeleteSentNotification(id: string) {
    const raw = await apiClient.del<void>(
        endpointConfig.notificationsSentById(id),
    )
    return handleResponse<ApiResponse<void>>(raw)
}
