import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'
import { normalizeList } from './utils/normalizeList'
import type { IAddress } from '@/domain/interfaces/IAddress'

export interface AddressDto {
    label?: string
    street: string
    floor?: string | null
    city: string
    postalCode?: string
    country: string
}

/**
 * Self-service addresses — its own CRUD resource (GET/POST/PUT/DELETE
 * /account/addresses), confirmed via the Bruno collection. Mirrors the
 * phone-numbers resource: not nested inside the profile payload.
 */
export async function apiGetAddresses() {
    const raw = await apiClient.get<IAddress[]>(endpointConfig.accountAddresses)
    const result = handleResponse<ApiResponse<IAddress[]>>(raw)
    return { ...result, data: normalizeList(result.data) }
}

export async function apiAddAddress(data: AddressDto) {
    const raw = await apiClient.post<IAddress>(
        endpointConfig.accountAddresses,
        data,
    )
    return handleResponse<ApiResponse<IAddress>>(raw)
}

export async function apiUpdateAddress(id: string, data: AddressDto) {
    const raw = await apiClient.put<null>(
        endpointConfig.accountAddressById(id),
        data,
    )
    return handleResponse<ApiResponse<null>>(raw)
}

export async function apiDeleteAddress(id: string) {
    const raw = await apiClient.del<null>(endpointConfig.accountAddressById(id))
    return handleResponse<ApiResponse<null>>(raw)
}
