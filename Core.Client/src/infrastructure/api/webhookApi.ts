import endpointConfig from '@/configs/endpoint.config'
import { apiClient, handleResponse } from '@/core'
import type { ApiResponse } from '@/core'

/**
 * Phase 14 — outbound webhooks of one workspace (workspace admin or platform admin).
 * Dates arrive in the backend's `ddMMyyyy HH:mm:ss` format (use `parseApiDate` / `formatApiDateTime`).
 */

/** One endpoint. The signing secret is never part of it — only `secretHint`. */
export interface WebhookEndpoint {
    id: string
    workspaceId: string
    name: string
    url: string
    eventTypes: string[]
    isEnabled: boolean
    secretHint: string
    disabledReason: string | null
    consecutiveFailures: number
    lastDeliveryAt: string | null
    lastSuccessAt: string | null
    createdAt: string
    updatedAt: string | null
}

/** Returned once by create and rotate: the endpoint plus its plain signing secret. It cannot be read again. */
export interface WebhookWithSecret {
    webhook: WebhookEndpoint
    secret: string
}

export interface WebhookEventType {
    key: string
    title: string
    description: string
}

export type WebhookDeliveryStatus = 'Pending' | 'Succeeded' | 'DeadLetter'

export interface WebhookDeliverySummary {
    id: string
    webhookId: string
    eventId: string
    eventType: string
    status: WebhookDeliveryStatus
    isTest: boolean
    attemptCount: number
    createdAt: string
    lastAttemptAt: string | null
    nextAttemptAt: string | null
    completedAt: string | null
    lastStatusCode: number | null
    lastError: string | null
    lastDurationMs: number | null
}

export interface WebhookDeliveryAttempt {
    attemptNumber: number
    attemptedAt: string
    durationMs: number
    statusCode: number | null
    error: string | null
    responseSnippet: string | null
}

export interface WebhookDeliveryDetail {
    delivery: WebhookDeliverySummary
    payload: string
    attempts: WebhookDeliveryAttempt[]
}

export interface PagedWebhookDeliveries {
    items: WebhookDeliverySummary[]
    page: number
    pageSize: number
    totalCount: number
}

export interface WebhookWriteBody {
    name: string
    url: string
    eventTypes: string[]
}

export interface WebhookUpdateBody extends WebhookWriteBody {
    isEnabled: boolean
}

export async function apiGetWebhookEventTypes(workspaceId: string) {
    const raw = await apiClient.get<WebhookEventType[]>(
        endpointConfig.webhookEventTypes(workspaceId),
    )
    return handleResponse<ApiResponse<WebhookEventType[]>>(raw)
}

export async function apiGetWebhooks(workspaceId: string) {
    const raw = await apiClient.get<WebhookEndpoint[]>(
        endpointConfig.webhooks(workspaceId),
    )
    return handleResponse<ApiResponse<WebhookEndpoint[]>>(raw)
}

/** Creates an endpoint; the response carries the one-time plain secret. */
export async function apiCreateWebhook(
    workspaceId: string,
    body: WebhookWriteBody,
) {
    const raw = await apiClient.post<WebhookWithSecret>(
        endpointConfig.webhooks(workspaceId),
        body,
    )
    return handleResponse<ApiResponse<WebhookWithSecret>>(raw)
}

export async function apiUpdateWebhook(
    workspaceId: string,
    webhookId: string,
    body: WebhookUpdateBody,
) {
    const raw = await apiClient.put<WebhookEndpoint>(
        endpointConfig.webhookById(workspaceId, webhookId),
        body,
    )
    return handleResponse<ApiResponse<WebhookEndpoint>>(raw)
}

export async function apiDeleteWebhook(workspaceId: string, webhookId: string) {
    const raw = await apiClient.del<null>(
        endpointConfig.webhookById(workspaceId, webhookId),
    )
    return handleResponse<ApiResponse<null>>(raw)
}

/** Replaces the signing secret; the old one stops working at once. The new one is shown once. */
export async function apiRotateWebhookSecret(
    workspaceId: string,
    webhookId: string,
) {
    const raw = await apiClient.post<WebhookWithSecret>(
        endpointConfig.webhookRotateSecret(workspaceId, webhookId),
    )
    return handleResponse<ApiResponse<WebhookWithSecret>>(raw)
}

/** Sends one `webhook.test` event now and returns the finished delivery. */
export async function apiSendWebhookTest(
    workspaceId: string,
    webhookId: string,
) {
    const raw = await apiClient.post<WebhookDeliveryDetail>(
        endpointConfig.webhookTest(workspaceId, webhookId),
    )
    return handleResponse<ApiResponse<WebhookDeliveryDetail>>(raw)
}

export async function apiGetWebhookDeliveries(
    workspaceId: string,
    webhookId: string,
    params: {
        status?: WebhookDeliveryStatus
        page?: number
        pageSize?: number
    },
) {
    const query = new URLSearchParams()
    if (params.status) query.set('status', params.status)
    if (params.page) query.set('page', String(params.page))
    if (params.pageSize) query.set('pageSize', String(params.pageSize))
    const qs = query.toString()
    const raw = await apiClient.get<PagedWebhookDeliveries>(
        `${endpointConfig.webhookDeliveries(workspaceId, webhookId)}${qs ? `?${qs}` : ''}`,
    )
    return handleResponse<ApiResponse<PagedWebhookDeliveries>>(raw)
}

export async function apiGetWebhookDelivery(
    workspaceId: string,
    webhookId: string,
    deliveryId: string,
) {
    const raw = await apiClient.get<WebhookDeliveryDetail>(
        endpointConfig.webhookDeliveryById(workspaceId, webhookId, deliveryId),
    )
    return handleResponse<ApiResponse<WebhookDeliveryDetail>>(raw)
}
