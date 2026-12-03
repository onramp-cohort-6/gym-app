import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'
import { normalizeList } from './utils/normalizeList'
import type { IPhoneNumber } from '@/domain/interfaces/IPhoneNumber'

export interface PhoneNumberDto {
    name: string
    dialCode: string
    number: string
}

export async function apiGetPhoneNumbers() {
    const raw = await apiClient.get<IPhoneNumber[]>(
        endpointConfig.accountPhoneNumbers,
    )
    const result = handleResponse<ApiResponse<IPhoneNumber[]>>(raw)
    return { ...result, data: normalizeList(result.data) }
}

export async function apiAddPhoneNumber(data: PhoneNumberDto) {
    const raw = await apiClient.post<IPhoneNumber>(
        endpointConfig.accountPhoneNumbers,
        data,
    )
    return handleResponse<ApiResponse<IPhoneNumber>>(raw)
}

export async function apiUpdatePhoneNumber(id: string, data: PhoneNumberDto) {
    const raw = await apiClient.put<null>(
        endpointConfig.accountPhoneNumberById(id),
        data,
    )
    return handleResponse<ApiResponse<null>>(raw)
}

/** Texts a 6-digit confirmation code to the number. Only call while `useMePolicy().isEnabled('phoneVerification')`. */
export async function apiSendPhoneCode(id: string) {
    const raw = await apiClient.post<null>(
        endpointConfig.accountPhoneNumberSendCode(id),
        {},
    )
    return handleResponse<ApiResponse<null>>(raw)
}

/** Confirms the number with the code that was texted to it. */
export async function apiConfirmPhoneNumber(id: string, code: string) {
    const raw = await apiClient.post<null>(
        endpointConfig.accountPhoneNumberConfirm(id),
        { code },
    )
    return handleResponse<ApiResponse<null>>(raw)
}

export async function apiDeletePhoneNumber(id: string) {
    const raw = await apiClient.del<null>(
        endpointConfig.accountPhoneNumberById(id),
    )
    return handleResponse<ApiResponse<null>>(raw)
}
