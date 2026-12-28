import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'

export interface PublicContactDto {
    /** Digits only, ready for a wa.me link. */
    whatsApp: string | null
    email: string | null
}

/** Public, no sign-in needed. */
export async function apiGetPublicContact() {
    const raw = await apiClient.get<PublicContactDto>(
        endpointConfig.publicContact,
    )
    return handleResponse<ApiResponse<PublicContactDto>>(raw)
}
