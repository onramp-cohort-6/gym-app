import endpointConfig from '@/configs/endpoint.config'
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'

/** One registered push device (`GET /account/push-devices`). The token itself is never returned, only a hint. */
export interface IPushDevice {
    id: string
    platform: 'web' | 'android' | 'ios'
    name: string | null
    /** Last characters of the token, to tell devices apart. */
    tokenHint: string
    lastSeenAt: string
    createdAt: string
}

/** Result of a test send: how many devices were tried, accepted by the provider, pruned (token rejected) or failed. */
export interface ITestPushResult {
    attempted: number
    delivered: number
    pruned: number
    failed: number
}

export async function apiGetPushDevices() {
    const raw = await apiClient.get<IPushDevice[]>(
        endpointConfig.accountPushDevices,
    )
    return handleResponse<ApiResponse<IPushDevice[]>>(raw)
}

/** Registers (or refreshes, per token) a device. A token another account holds moves to the caller. */
export async function apiRegisterPushDevice(
    token: string,
    platform: IPushDevice['platform'],
    name: string | null,
) {
    const raw = await apiClient.post<IPushDevice>(
        endpointConfig.accountPushDevices,
        { token, platform, name },
    )
    return handleResponse<ApiResponse<IPushDevice>>(raw)
}

export async function apiRemovePushDevice(id: string) {
    const raw = await apiClient.del<null>(
        endpointConfig.accountPushDeviceById(id),
    )
    return handleResponse<ApiResponse<null>>(raw)
}

/** Sends a test push to the caller's own devices (all of them, or just `deviceId`). */
export async function apiSendTestPush(deviceId?: string) {
    const raw = await apiClient.post<ITestPushResult>(
        endpointConfig.accountPushDevicesTest,
        { deviceId: deviceId ?? null },
    )
    return handleResponse<ApiResponse<ITestPushResult>>(raw)
}
