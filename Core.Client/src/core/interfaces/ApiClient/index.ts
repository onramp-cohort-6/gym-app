import ApiResponse from '../ApiResponse'

export default interface ApiClient {
    get<T = unknown>(
        endPoint: string,
        headers?: Record<string, string>,
    ): Promise<ApiResponse<T>>
    post<T = unknown>(
        endPoint: string,
        body?: unknown,
        headers?: Record<string, string>,
    ): Promise<ApiResponse<T>>
    put<T = unknown>(
        endPoint: string,
        body?: unknown,
        headers?: Record<string, string>,
    ): Promise<ApiResponse<T>>
    patch<T = unknown>(
        endPoint: string,
        body?: unknown,
        headers?: Record<string, string>,
    ): Promise<ApiResponse<T>>
    del<T = unknown>(
        endPoint: string,
        headers?: Record<string, string>,
    ): Promise<ApiResponse<T>>
    sendFormData<T = unknown>(
        method: 'POST' | 'PUT' | 'PATCH',
        endPoint: string,
        formData: FormData,
        headers?: Record<string, string>,
    ): Promise<ApiResponse<T>>
    sendUrlEncoded<T = unknown>(
        method: 'POST' | 'PUT' | 'PATCH',
        endPoint: string,
        data: Record<string, string | number | boolean>,
        headers?: Record<string, string>,
    ): Promise<ApiResponse<T>>
    all<T = unknown>(
        requests: Promise<ApiResponse<T>>[],
    ): Promise<ApiResponse<T>[]>
}
