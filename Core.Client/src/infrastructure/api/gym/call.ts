import { apiClient, handleResponse, NotImplementedError } from '@/core'
import type { ApiResponse } from '@/core'
import type { components, paths } from '../generated/gym'

/**
 * Typed bridge between the generated gym types (`../generated/gym`) and the shared `apiClient`.
 *
 * `call(method, path, options)` takes a path exactly as the OpenAPI document spells it (for example
 * `'/api/v1/challenges/{id}'`) and only accepts a method that path has. `options` is typed from the operation:
 * `params` (path), `query`, `headers` and `body` are required, optional or absent just as the spec says. The
 * result is the envelope's `payload`, or `void` for operations that answer a bare `BaseResponse`.
 *
 * Errors are the existing typed errors from `@/core` (`handleResponse`), except a 501 (`Stub.Disabled`, a
 * contract stub with `Stubs:Enabled` off), which is a `NotImplementedError` with the code kept.
 */

export type HttpMethod = 'get' | 'post' | 'put' | 'delete'

/** Every schema of the gym modules, by name: `GymSchema<'ChallengeDto'>`. */
export type GymSchema<K extends keyof components['schemas']> =
    components['schemas'][K]

/** Paths that have an operation for `M`. */
export type PathFor<M extends HttpMethod> = {
    [P in keyof paths]-?: [NonNullable<paths[P][M]>] extends [never] ? never : P
}[keyof paths]

type Operation<M extends HttpMethod, P extends PathFor<M>> = NonNullable<
    paths[P][M]
>

type Params<O> = O extends { parameters: infer X } ? X : never
type Json<T> = T extends { content: { 'application/json': infer B } }
    ? B
    : never
type RequestBody<O> = O extends { requestBody: infer R }
    ? Json<R>
    : O extends { requestBody?: infer R }
      ? Json<R> | undefined
      : undefined

/** `{ key: T }`, `{ key?: T }` when the spec makes it optional, or nothing when the operation has none. */
type Slot<K extends string, T> = [NonNullable<T>] extends [never]
    ? unknown
    : undefined extends T
      ? { [Key in K]?: NonNullable<T> }
      : { [Key in K]: NonNullable<T> }

type Param<O, K extends string> = K extends keyof Params<O>
    ? Params<O>[K]
    : undefined

export type CallOptions<O> = Slot<'params', Param<O, 'path'>> &
    Slot<'query', Param<O, 'query'>> &
    Slot<'headers', Param<O, 'header'>> &
    Slot<'body', RequestBody<O>>

type Envelope<O> = O extends { responses: { 200: infer R } } ? Json<R> : never

/** The `payload` of the 200 envelope, or `void` when the operation returns a bare `BaseResponse`. */
export type Payload<O> = 'payload' extends keyof Envelope<O>
    ? NonNullable<Envelope<O>['payload' & keyof Envelope<O>]>
    : void

/** The query parameters of one route: `GymQuery<'get', '/api/v1/payments'>`. */
export type GymQuery<M extends HttpMethod, P extends PathFor<M>> = NonNullable<
    Param<Operation<M, P>, 'query'>
>

/** The options argument may be left out when nothing in it is required. */
type OptionsArg<O> =
    Partial<CallOptions<O>> extends CallOptions<O>
        ? [options?: CallOptions<O>]
        : [options: CallOptions<O>]

type QueryValue = string | number | boolean | null | undefined
interface RawOptions {
    params?: Record<string, string | number>
    query?: Record<string, QueryValue | readonly QueryValue[]>
    headers?: Record<string, string | number | undefined>
    body?: unknown
}

/** `apiClient` already points at `/api/v1` (`VITE_API_BASE_URL`); the spec's paths repeat it. */
const SPEC_PREFIX = /^\/api\/v1(?=\/)/i

function buildUrl(
    path: string,
    params: RawOptions['params'] = {},
    query: RawOptions['query'] = {},
): string {
    const filled = path
        .replace(SPEC_PREFIX, '')
        .replace(/\{([^}]+)\}/g, (_, name: string) => {
            const value = params[name]
            if (value === undefined) {
                throw new Error(`Missing path parameter "${name}" for ${path}.`)
            }
            // encodeURIComponent keeps dots, and "." or ".." would make the URL resolve to another route.
            if (value === '.' || value === '..') {
                throw new Error(`Invalid path parameter "${name}" for ${path}.`)
            }
            return encodeURIComponent(String(value))
        })

    const search = new URLSearchParams()
    for (const [key, value] of Object.entries(query)) {
        const values: readonly QueryValue[] = Array.isArray(value)
            ? value
            : [value as QueryValue]
        for (const item of values) {
            if (item !== undefined && item !== null && item !== '') {
                search.append(key, String(item))
            }
        }
    }
    const qs = search.toString()
    return qs ? `${filled}?${qs}` : filled
}

function toHeaders(
    headers: RawOptions['headers'],
): Record<string, string> | undefined {
    if (!headers) return undefined
    const result: Record<string, string> = {}
    for (const [key, value] of Object.entries(headers)) {
        if (value !== undefined) result[key] = String(value)
    }
    return result
}

export async function call<M extends HttpMethod, P extends PathFor<M>>(
    method: M,
    path: P,
    ...[options]: OptionsArg<Operation<M, P>>
): Promise<Payload<Operation<M, P>>> {
    type T = Payload<Operation<M, P>>
    const raw = (options ?? {}) as RawOptions
    const url = buildUrl(path, raw.params, raw.query)
    const headers = toHeaders(raw.headers)

    let response: ApiResponse<T>
    switch (method) {
        case 'get':
            response = await apiClient.get<T>(url, headers)
            break
        case 'post':
            response = await apiClient.post<T>(url, raw.body, headers)
            break
        case 'put':
            response = await apiClient.put<T>(url, raw.body, headers)
            break
        case 'delete':
            response = await apiClient.del<T>(url, headers)
            break
        default:
            throw new Error(`Unsupported method ${String(method)}.`)
    }

    if (response.status === 501) {
        throw new NotImplementedError(
            response.message || 'Not implemented yet.',
            response.errors ?? undefined,
            response.code,
        )
    }

    // A success envelope carries its payload; operations typed `void` ignore it.
    return handleResponse<ApiResponse<T>>(response).data as T
}
