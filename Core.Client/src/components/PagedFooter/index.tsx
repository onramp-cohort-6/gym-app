import Input from '@/kit/ui/Input'
import Pagination from '@/kit/ui/Pagination'
import type { PagedFooterProps, PagedSearchProps } from './interfaces'

/** Pager under a server-paged list; renders nothing while everything fits on one page. */
export const PagedFooter = ({
    page,
    pageSize,
    totalCount,
    onPageChange,
    className,
}: PagedFooterProps) => {
    if (totalCount <= pageSize) return null
    return (
        <div className={className ?? 'flex justify-center pt-3'}>
            <Pagination
                displayTotal
                currentPage={page}
                pageSize={pageSize}
                total={totalCount}
                onChange={onPageChange}
            />
        </div>
    )
}

/** Search box of a server-paged list (the caller debounces and refetches). */
export const PagedSearch = ({
    value,
    onChange,
    placeholder,
    className,
}: PagedSearchProps) => (
    <Input
        size="sm"
        className={className}
        value={value}
        placeholder={placeholder}
        onChange={(event) => onChange(event.target.value)}
    />
)

export default PagedFooter
