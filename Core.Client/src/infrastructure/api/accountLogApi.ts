import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'

export interface ActivityEvent {
    type: string
    dateTime: number
    ticket?: string
    status?: number
    userName?: string
    userImg?: string
    comment?: string
    tags?: string[]
    files?: string[]
    assignee?: string
}

export interface ActivityGroup {
    id: string
    date: number
    events: ActivityEvent[]
}

export interface GetActivityLogResponse {
    data: ActivityGroup[]
    loadable: boolean
}

export async function apiGetAccountLogs(params: { activityIndex: number }) {
    const raw = await apiClient.get<GetActivityLogResponse>(
        `${endpointConfig.accountLogs}?activityIndex=${params.activityIndex}`,
    )
    return handleResponse<ApiResponse<GetActivityLogResponse>>(raw)
}
