import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'

export async function apiGetNotificationCount() {
    const raw = await apiClient.get<{ count: number }>('/notification/count')
    return handleResponse<ApiResponse<{ count: number }>>(raw)
}

export async function apiGetNotificationList() {
    type NotificationDto = {
        id: string
        target: string
        description: string
        date: string
        image: string
        type: number
        location: string
        locationLabel: string
        status: string
        readed: boolean
    }

    const raw = await apiClient.get<NotificationDto[]>('/notification/list')
    return handleResponse<ApiResponse<NotificationDto[]>>(raw)
}

export async function apiGetSearchResult<T>(params: { query: string }) {
    const qs = new URLSearchParams({ query: params.query }).toString()
    const raw = await apiClient.get<T>(`/search/query?${qs}`)
    return handleResponse<ApiResponse<T>>(raw)
}
