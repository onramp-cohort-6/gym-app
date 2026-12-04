export interface PagedFooterProps {
    page: number
    pageSize: number
    totalCount: number
    onPageChange: (page: number) => void
    className?: string
}

export interface PagedSearchProps {
    value: string
    onChange: (value: string) => void
    placeholder?: string
    className?: string
}
