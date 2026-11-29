import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'
import type { IPermission } from '@/domain/interfaces/IPermission'

export async function apiGetPermissions() {
    const raw = await apiClient.get<IPermission[]>(endpointConfig.permissions)
    return handleResponse<ApiResponse<IPermission[]>>(raw)
}

export async function apiGetMyPermissions() {
    const raw = await apiClient.get<string[]>(endpointConfig.myPermissions)
    return handleResponse<ApiResponse<string[]>>(raw)
}
