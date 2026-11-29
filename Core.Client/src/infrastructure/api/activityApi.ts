import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'
import type {
    IActivityLog,
    IPagedActivityLog,
} from '@/domain/interfaces/IActivityLog'

/** GET /activity wire rows — `workspaceId` is optional on the wire, normalized to null. */
interface ActivityLogWire extends Omit<IActivityLog, 'workspaceId'> {
    workspaceId?: string | null
}

interface PagedActivityLogWire extends Omit<IPagedActivityLog, 'items'> {
    items: ActivityLogWire[]
}

function toActivityLog(wire: ActivityLogWire): IActivityLog {
    const { workspaceId, ...rest } = wire
    return { ...rest, workspaceId: workspaceId ?? null }
}

function toPagedActivityLog(wire: PagedActivityLogWire): IPagedActivityLog {
    return { ...wire, items: wire.items.map(toActivityLog) }
}

export interface ActivityQueryParams {
    userId?: string
    workspaceId?: string
    entityType?: string
    entityId?: string
    action?: string
    from?: string
    to?: string
    page?: number
    pageSize?: number
}

function buildQs(params: ActivityQueryParams): string {
    const entries = Object.entries({
        userId: params.userId,
        workspaceId: params.workspaceId,
        entityType: params.entityType,
        entityId: params.entityId,
        action: params.action,
        from: params.from,
        to: params.to,
        page: params.page,
        pageSize: params.pageSize,
    }).filter(([, v]) => v !== undefined && v !== '')
    if (!entries.length) return ''
    return (
        '?' +
        new URLSearchParams(entries.map(([k, v]) => [k, String(v)])).toString()
    )
}

export async function apiGetActivity(params: ActivityQueryParams = {}) {
    const qs = buildQs({ page: 1, pageSize: 50, ...params })
    const raw = await apiClient.get<PagedActivityLogWire>(
        `${endpointConfig.activity}${qs}`,
    )
    const result = handleResponse<ApiResponse<PagedActivityLogWire>>(raw)
    return { ...result, data: result.data && toPagedActivityLog(result.data) }
}

export async function apiGetUserActivity(
    userId: string,
    params: ActivityQueryParams = {},
) {
    const qs = buildQs({ page: 1, pageSize: 50, ...params })
    const raw = await apiClient.get<PagedActivityLogWire>(
        `${endpointConfig.userActivity(userId)}${qs}`,
    )
    const result = handleResponse<ApiResponse<PagedActivityLogWire>>(raw)
    return { ...result, data: result.data && toPagedActivityLog(result.data) }
}

export async function apiGetEntityActivity(
    type: string,
    id: string,
    params: ActivityQueryParams = {},
) {
    const qs = buildQs({ page: 1, pageSize: 50, ...params })
    const raw = await apiClient.get<PagedActivityLogWire>(
        `${endpointConfig.entityActivity(type, id)}${qs}`,
    )
    const result = handleResponse<ApiResponse<PagedActivityLogWire>>(raw)
    return { ...result, data: result.data && toPagedActivityLog(result.data) }
}
