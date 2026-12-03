import type { ReactNode } from 'react'

export interface LedgerMobileListProps<T> {
    items: T[]
    getKey: (item: T) => string
    /** Render one row — usually a `LedgerMobileRow`. */
    renderRow: (item: T) => ReactNode
    /** Optional group label per item — a heading renders whenever the label
     *  changes between consecutive items (e.g. "Today" / "Yesterday"). */
    groupLabel?: (item: T) => string | null
    /** Skeleton rows while the first page loads. Default false. */
    loading?: boolean
    /** Skeleton row count while loading. Default 5. */
    skeletonRows?: number
    /** Shown when the list is empty and not loading. */
    emptyText: string
    /** More rows available on the server — shows the "Load more" button. */
    hasMore?: boolean
    /** Spinner state on the "Load more" button. */
    loadingMore?: boolean
    onLoadMore?: () => void
    className?: string
}
