import endpointConfig from '@/configs/endpoint.config'
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'

/**
 * One feature at one level. `enabled` is that level's own switch (no row means on); `available` is false
 * when a higher level already switched the feature off (a lower level can only turn a feature off).
 */
export interface FeatureSwitchItem {
    key: string
    title: string
    group: string
    enabled: boolean
    available: boolean
}

interface SetBody {
    enabled: boolean
}

const list = async (url: string) => {
    const raw = await apiClient.get<FeatureSwitchItem[]>(url)
    return handleResponse<ApiResponse<FeatureSwitchItem[]>>(raw)
}

const put = async (url: string, enabled: boolean) => {
    const raw = await apiClient.put<null>(url, { enabled } satisfies SetBody)
    return handleResponse<ApiResponse<null>>(raw)
}

/** Platform admin: the platform switches. */
export const apiGetPlatformFeatures = () =>
    list(endpointConfig.platformFeatures)

export const apiSetPlatformFeature = (key: string, enabled: boolean) =>
    put(endpointConfig.platformFeature(key), enabled)

/** Platform admin: one organisation's switches. */
export const apiGetWorkspaceFeatures = (workspaceId: string) =>
    list(endpointConfig.platformWorkspaceFeatures(workspaceId))

export const apiSetWorkspaceFeature = (
    workspaceId: string,
    key: string,
    enabled: boolean,
) => put(endpointConfig.platformWorkspaceFeature(workspaceId, key), enabled)

/** Organisation admin (or platform admin): one member's switches in that organisation. */
export const apiGetMemberFeatures = (workspaceId: string, userId: string) =>
    list(endpointConfig.workspaceMemberFeatures(workspaceId, userId))

export const apiSetMemberFeature = (
    workspaceId: string,
    userId: string,
    key: string,
    enabled: boolean,
) =>
    put(
        endpointConfig.workspaceMemberFeature(workspaceId, userId, key),
        enabled,
    )

/** Platform admin: first-run setup wizard status. */
export async function apiGetSetupStatus() {
    const raw = await apiClient.get<{ completed: boolean }>(
        endpointConfig.platformSetup,
    )
    return handleResponse<ApiResponse<{ completed: boolean }>>(raw)
}

export async function apiCompleteSetup() {
    const raw = await apiClient.post<null>(endpointConfig.platformSetupComplete)
    return handleResponse<ApiResponse<null>>(raw)
}
