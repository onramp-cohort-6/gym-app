import endpointConfig from '@/configs/endpoint.config'
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import type { ISession } from '@/domain/interfaces/ISession'

export async function apiGetMySessions() {
    const raw = await apiClient.get<ISession[]>(endpointConfig.accountSessions)
    return handleResponse<ApiResponse<ISession[]>>(raw)
}

export async function apiRevokeSession(sessionId: string) {
    const raw = await apiClient.del<void>(
        endpointConfig.accountSessionById(sessionId),
    )
    return handleResponse<ApiResponse<void>>(raw)
}

export async function apiRevokeOtherSessions() {
    const raw = await apiClient.del<void>(endpointConfig.accountSessionsOthers)
    return handleResponse<ApiResponse<void>>(raw)
}
