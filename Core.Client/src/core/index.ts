// ── Errors ────────────────────────────────────────────────────────────────────
export * from './errors'
export { default as ApiError } from './errors'

// ── Response types & processor ────────────────────────────────────────────────
export type { default as ApiResponse } from './interfaces/ApiResponse'
export type { default as PaginatedApiResponse } from './interfaces/PaginatedApiResponse'
export type { ServiceResult } from '../infrastructure/http/client/HandleResponse'
export {
    handleResponse,
    isSuccessStatus,
    throwMappedApiError,
} from '../infrastructure/http/client/HandleResponse'

// ── API contract & implementation ─────────────────────────────────────────────
export type { default as ApiClient } from './interfaces/ApiClient'
export type { default as TokenProvider } from './interfaces/TokenProvider'
export { Api } from '../infrastructure/http/client/ApiClient'
export { CookieTokenProvider } from './CookieTokenProvider'
export { MemoryTokenProvider } from './MemoryTokenProvider'
export { BaseService } from '../infrastructure/http/client/BaseService'
export {
    apiClient,
    tokenProvider,
    setUnauthorizedRedirect,
} from '../infrastructure/http/client/ApiProvider'

// ── Domain base ───────────────────────────────────────────────────────────────
export type { default as IBaseEntity } from '../domain/interfaces/IBaseEntity'
export type { default as IAuditableEntity } from '../domain/interfaces/IAuditableEntity'
export { BaseEntity } from '../domain/base/BaseEntity'
export { AuditableEntity } from '../domain/base/AuditableEntity'
