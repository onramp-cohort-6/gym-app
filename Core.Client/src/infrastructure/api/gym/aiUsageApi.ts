import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'
import endpointConfig from '@/configs/endpoint.config'

/**
 * M11 AI usage (F26): what the gym's AI features cost, per day and feature (gym admin only, 403
 * `Workspace.NotAdmin` for anyone else). The route is in `docs/gym/api-contract.md` but not yet in the OpenAPI
 * snapshot, so these types are written by hand; move them to the generated client once it lists `/ai-usage`.
 */

export interface AiUsageItemDto {
    /** Gym-local day, `ddMMyyyy`. */
    date: string
    /** `Assistant`, `Buddy`, `Coach` or `Embedding`. */
    feature: string
    requests: number
    promptTokens: number
    completionTokens: number
    costUsd: number
}

interface AiUsageWire {
    items?: AiUsageItemDto[]
}

export interface AiUsageQuery {
    /** Gym-local `ddMMyyyy`. */
    from: string
    /** Gym-local `ddMMyyyy`. */
    to: string
}

/** The usage rows of a date range. Totals are summed by the page from these rows. */
export async function apiGetAiUsage(
    query: AiUsageQuery,
): Promise<AiUsageItemDto[]> {
    const params = new URLSearchParams({ from: query.from, to: query.to })
    const raw = await apiClient.get<AiUsageWire>(
        `${endpointConfig.aiUsage}?${params.toString()}`,
    )
    const result = handleResponse<ApiResponse<AiUsageWire>>(raw)
    return result.data?.items ?? []
}
