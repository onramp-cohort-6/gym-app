import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'
import { pageQuery, toPagedResult } from './utils/paging'
import type { PageParams, PagedResult } from './utils/paging'

/** One API key of the session workspace — `GET /workspaces/mine/api-keys`. The key itself and its hash are
 *  never returned; `prefix` is the public start of the key. Dates arrive as `ddMMyyyy HH:mm:ss` (use
 *  `parseApiDate`/`formatApiDate`). */
export interface ApiKeySummary {
    id: string
    name: string
    prefix: string
    scopes: string[]
    status: 'Active' | 'Expired' | 'Revoked'
    createdAt: string
    createdByUserId: string
    createdByName: string | null
    expiresAt: string | null
    lastUsedAt: string | null
    lastUsedIp: string | null
    revokedAt: string | null
}

/** A permission an API key may carry; `canGrant` is false when the caller does not hold it themselves. */
export interface ApiKeyScope {
    name: string
    description: string
    canGrant: boolean
}

export interface CreateApiKeyBody {
    name: string
    scopes: string[]
    /** 1–730, or null for a key that never expires. */
    expiresInDays: number | null
}

/** The only response that ever contains the plaintext `key` — shown once, never retrievable again. */
export interface CreatedApiKey {
    apiKey: ApiKeySummary
    key: string
}

/** Workspace admin: one page of the session workspace's keys (active, expired, revoked), newest first. */
export async function apiGetApiKeys(params: PageParams = {}) {
    const raw = await apiClient.get<PagedResult<ApiKeySummary>>(
        `${endpointConfig.workspaceApiKeys}${pageQuery(params)}`,
    )
    const result = handleResponse<ApiResponse<PagedResult<ApiKeySummary>>>(raw)
    return {
        ...result,
        data: toPagedResult(result.data, (key: ApiKeySummary) => key),
    }
}

/** Workspace admin: the scopes a key may have and which of them the caller can grant. */
export async function apiGetApiKeyScopes() {
    const raw = await apiClient.get<ApiKeyScope[]>(
        endpointConfig.workspaceApiKeyScopes,
    )
    return handleResponse<ApiResponse<ApiKeyScope[]>>(raw)
}

/** Workspace admin: mints a key. The response carries the plaintext key exactly once. */
export async function apiCreateApiKey(body: CreateApiKeyBody) {
    const raw = await apiClient.post<CreatedApiKey>(
        endpointConfig.workspaceApiKeys,
        body,
    )
    return handleResponse<ApiResponse<CreatedApiKey>>(raw)
}

/** Workspace admin: revokes a key; it is refused from the next request on. */
export async function apiRevokeApiKey(apiKeyId: string) {
    const raw = await apiClient.del<null>(
        endpointConfig.workspaceApiKeyById(apiKeyId),
    )
    return handleResponse<ApiResponse<null>>(raw)
}
