import {
    BadRequestError,
    ConflictError,
    ForbiddenError,
    NotFoundError,
    ServerError,
    TooManyRequestsError,
    UnauthorizedError,
    UnprocessableEntityError,
} from '../../../../core/errors'
import ApiResponse from '../../../../core/interfaces/ApiResponse'
import {
    EMAIL_VERIFICATION_REQUIRED_CODE,
    EMAIL_VERIFICATION_REQUIRED_EVENT,
} from '../../../../domain/constants/emailVerification.constant'

/**
 * Dynamically infers the result shape based on the Response type.
 * It omits the network-level properties (status, message, errors, payload, code)
 * and extracts the payload into a standard `data` property.
 * This preserves any extra attributes like pagination (pageNumber, etc.).
 */
export type ServiceResult<TResponse extends ApiResponse<unknown>> = Omit<
    TResponse,
    'status' | 'message' | 'payload' | 'errors' | 'code'
> & {
    data: TResponse['payload']
}

export function isSuccessStatus(status: number): boolean {
    return status >= 200 && status < 300
}

export function createSuccessResult<TResponse extends ApiResponse<unknown>>(
    response: TResponse,
): ServiceResult<TResponse> {
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const { payload, ...extraAttributes } = response as any
    delete extraAttributes.status
    delete extraAttributes.message
    delete extraAttributes.payload
    delete extraAttributes.errors
    delete extraAttributes.code

    return {
        data: payload,
        ...extraAttributes,
    } as ServiceResult<TResponse>
}

export function throwMappedApiError(
    status: number,
    message?: string,
    fieldErrors?: Record<string, string[]>,
    code?: string | null,
): never {
    const errorMessage = message || 'An unexpected error occurred.'

    switch (status) {
        case 400:
            throw new BadRequestError(errorMessage, fieldErrors, code)
        case 401:
            throw new UnauthorizedError(errorMessage, fieldErrors, code)
        case 403:
            if (
                code === EMAIL_VERIFICATION_REQUIRED_CODE &&
                typeof window !== 'undefined'
            ) {
                window.dispatchEvent(
                    new Event(EMAIL_VERIFICATION_REQUIRED_EVENT),
                )
            }
            throw new ForbiddenError(errorMessage, fieldErrors, code)
        case 404:
            throw new NotFoundError(errorMessage, fieldErrors, code)
        case 409:
            throw new ConflictError(errorMessage, fieldErrors, code)
        case 422:
            throw new UnprocessableEntityError(errorMessage, fieldErrors, code)
        case 429:
            throw new TooManyRequestsError(errorMessage, fieldErrors, code)
        default:
            throw new ServerError(errorMessage, fieldErrors, code)
    }
}

export function handleResponse<TResponse extends ApiResponse<unknown>>(
    response: TResponse,
): ServiceResult<TResponse> {
    const { status, message } = response
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const fieldErrors = (response as any).errors
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const code = (response as any).code

    if (isSuccessStatus(status)) {
        return createSuccessResult(response)
    }

    throwMappedApiError(status, message, fieldErrors, code)
}
