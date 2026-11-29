/**
 * Base API error — all HTTP errors extend this.
 * Carries the HTTP status code, optional field errors, and the backend's
 * stable machine-readable error `code` (e.g. "Users.CannotDeleteSelf").
 * Branch on `code` for specific UI messaging — never on `message` text.
 */
export default class ApiError extends Error {
    readonly status: number
    readonly errors?: Record<string, string[]>
    readonly code?: string | null

    constructor(
        message: string,
        status: number,
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message)
        this.name = 'ApiError'
        this.status = status
        this.errors = errors
        this.code = code
        // Restore prototype chain (required when extending built-ins in TS)
        Object.setPrototypeOf(this, new.target.prototype)
    }
}

// ─── 4xx Client Errors ────────────────────────────────────────────────────────

export class BadRequestError extends ApiError {
    constructor(
        message = 'Bad Request',
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message, 400, errors, code)
        this.name = 'BadRequestError'
    }
}

export class UnauthorizedError extends ApiError {
    constructor(
        message = 'Unauthorized',
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message, 401, errors, code)
        this.name = 'UnauthorizedError'
    }
}

export class ForbiddenError extends ApiError {
    constructor(
        message = 'Forbidden',
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message, 403, errors, code)
        this.name = 'ForbiddenError'
    }
}

export class NotFoundError extends ApiError {
    constructor(
        message = 'Not Found',
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message, 404, errors, code)
        this.name = 'NotFoundError'
    }
}

export class ConflictError extends ApiError {
    constructor(
        message = 'Conflict',
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message, 409, errors, code)
        this.name = 'ConflictError'
    }
}

export class UnprocessableEntityError extends ApiError {
    constructor(
        message = 'Unprocessable Entity',
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message, 422, errors, code)
        this.name = 'UnprocessableEntityError'
    }
}

export class TooManyRequestsError extends ApiError {
    constructor(
        message = 'Too Many Requests',
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message, 429, errors, code)
        this.name = 'TooManyRequestsError'
    }
}

// ─── 5xx Server Errors ────────────────────────────────────────────────────────

export class ServerError extends ApiError {
    constructor(
        message = 'Internal Server Error',
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message, 500, errors, code)
        this.name = 'ServerError'
    }
}

export class NotImplementedError extends ApiError {
    constructor(
        message = 'Not Implemented',
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message, 501, errors, code)
        this.name = 'NotImplementedError'
    }
}

export class BadGatewayError extends ApiError {
    constructor(
        message = 'Bad Gateway',
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message, 502, errors, code)
        this.name = 'BadGatewayError'
    }
}

export class ServiceUnavailableError extends ApiError {
    constructor(
        message = 'Service Unavailable',
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message, 503, errors, code)
        this.name = 'ServiceUnavailableError'
    }
}

export class GatewayTimeoutError extends ApiError {
    constructor(
        message = 'Gateway Timeout',
        errors?: Record<string, string[]>,
        code?: string | null,
    ) {
        super(message, 504, errors, code)
        this.name = 'GatewayTimeoutError'
    }
}

// ─── Network / Client-side Errors ─────────────────────────────────────────────

/** Thrown when fetch() itself rejects (no network, DNS failure, CORS, etc.) */
export class NetworkError extends Error {
    constructor(message = 'Network error — please check your connection') {
        super(message)
        this.name = 'NetworkError'
        Object.setPrototypeOf(this, new.target.prototype)
    }
}

/** Thrown when the response body cannot be parsed as JSON */
export class ParseError extends Error {
    constructor(message = 'Failed to parse server response') {
        super(message)
        this.name = 'ParseError'
        Object.setPrototypeOf(this, new.target.prototype)
    }
}
