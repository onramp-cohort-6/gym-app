import { handleResponse, ServiceResult } from '../HandleResponse'
import ApiResponse from '../../../../core/interfaces/ApiResponse'
import ApiClient from '../../../../core/interfaces/ApiClient'

export abstract class BaseService {
    protected readonly api: ApiClient

    constructor(api: ApiClient) {
        this.api = api
    }

    protected async get<TResponse extends ApiResponse<unknown>>(
        endPoint: string,
    ): Promise<ServiceResult<TResponse>> {
        // eslint-disable-next-line @typescript-eslint/no-explicit-any
        const raw = await this.api.get<any>(endPoint)
        return handleResponse<TResponse>(raw as unknown as TResponse)
    }

    protected async post<TResponse extends ApiResponse<unknown>>(
        endPoint: string,
        body: unknown,
    ): Promise<ServiceResult<TResponse>> {
        // eslint-disable-next-line @typescript-eslint/no-explicit-any
        const raw = await this.api.post<any>(endPoint, body)
        return handleResponse<TResponse>(raw as unknown as TResponse)
    }

    protected async put<TResponse extends ApiResponse<unknown>>(
        endPoint: string,
        body: unknown,
    ): Promise<ServiceResult<TResponse>> {
        // eslint-disable-next-line @typescript-eslint/no-explicit-any
        const raw = await this.api.put<any>(endPoint, body)
        return handleResponse<TResponse>(raw as unknown as TResponse)
    }

    protected async patch<TResponse extends ApiResponse<unknown>>(
        endPoint: string,
        body: unknown,
    ): Promise<ServiceResult<TResponse>> {
        // eslint-disable-next-line @typescript-eslint/no-explicit-any
        const raw = await this.api.patch<any>(endPoint, body)
        return handleResponse<TResponse>(raw as unknown as TResponse)
    }

    protected async del<TResponse extends ApiResponse<unknown>>(
        endPoint: string,
    ): Promise<ServiceResult<TResponse>> {
        // eslint-disable-next-line @typescript-eslint/no-explicit-any
        const raw = await this.api.del<any>(endPoint)
        return handleResponse<TResponse>(raw as unknown as TResponse)
    }

    protected async postForm<TResponse extends ApiResponse<unknown>>(
        endPoint: string,
        formData: FormData,
        method: 'POST' | 'PUT' | 'PATCH' = 'POST',
    ): Promise<ServiceResult<TResponse>> {
        // eslint-disable-next-line @typescript-eslint/no-explicit-any
        const raw = await this.api.sendFormData<any>(method, endPoint, formData)
        return handleResponse<TResponse>(raw as unknown as TResponse)
    }
}
