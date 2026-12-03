import classNames from 'classnames'
import Button from '@/kit/ui/Button'
import Skeleton from '@/kit/ui/Skeleton'
import i18n from '@/locales'
import type { LedgerMobileListProps } from './interfaces'
import useLedgerMobileList from './hooks'

export type { LedgerMobileListProps } from './interfaces'

/** Generic phone list — compact rows, skeleton placeholders, empty state and
 *  a "Load more" pager instead of numbered pagination. Rows are supplied by
 *  the caller, typically `LedgerMobileRow` (a full-width ≥56px button). */
export default function LedgerMobileList<T>(props: LedgerMobileListProps<T>) {
    const {
        items,
        getKey,
        renderRow,
        groupLabel,
        loading = false,
        skeletonRows = 5,
        emptyText,
        hasMore = false,
        loadingMore = false,
        onLoadMore,
        className,
    } = props
    const { showGroupLabel } = useLedgerMobileList()

    if (loading) {
        return (
            <div className={classNames('flex flex-col', className)}>
                {Array.from({ length: skeletonRows }).map((_, i) => (
                    <div
                        key={i}
                        className="flex min-h-14 items-center gap-3 border-b border-gray-100 px-4 py-3 dark:border-gray-800"
                    >
                        <Skeleton
                            variant="circle"
                            width={28}
                            height={28}
                            className="shrink-0"
                        />
                        <div className="min-w-0 flex-1">
                            <Skeleton height={12} className="w-2/5" />
                            <Skeleton height={10} className="mt-1.5 w-3/5" />
                        </div>
                        <Skeleton height={14} className="w-16 shrink-0" />
                    </div>
                ))}
            </div>
        )
    }

    return (
        <div className={classNames('flex flex-col', className)}>
            {items.length === 0 ? (
                <p className="px-4 py-8 text-center text-sm text-gray-400">
                    {emptyText}
                </p>
            ) : (
                <div role="list">
                    {items.map((item, index) => {
                        const label = groupLabel?.(item) ?? null
                        const prevLabel =
                            index > 0
                                ? (groupLabel?.(items[index - 1]) ?? null)
                                : null
                        return (
                            <div key={getKey(item)} role="listitem">
                                {showGroupLabel(label, prevLabel) && (
                                    <div className="px-4 pb-1 pt-4 text-xs font-semibold uppercase tracking-wide text-gray-400">
                                        {label}
                                    </div>
                                )}
                                {renderRow(item)}
                            </div>
                        )
                    })}
                </div>
            )}
            {hasMore && onLoadMore && (
                <div className="px-4 py-3">
                    <Button
                        block
                        size="sm"
                        loading={loadingMore}
                        onClick={onLoadMore}
                    >
                        {i18n.t('ledger.components.loadMore')}
                    </Button>
                </div>
            )}
        </div>
    )
}
