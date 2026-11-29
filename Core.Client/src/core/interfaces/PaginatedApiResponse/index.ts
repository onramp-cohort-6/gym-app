import ApiResponse from '../ApiResponse'

export default interface PaginatedApiResponse<T> extends ApiResponse<T> {
    pageNumber: number
    pageSize: number
    totalCount: number
    hasPreviousPage: boolean
    hasNextPage: boolean
}
